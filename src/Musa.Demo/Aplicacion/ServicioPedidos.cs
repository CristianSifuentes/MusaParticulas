// Aplicacion/ServicioPedidos.cs · el CASO DE USO: coordina a los órganos sin hacer el trabajo de ninguno.
using Musa.Demo.Dominio;     // la célula Pedido, Resultado y las reglas de descuento
using Musa.Demo.Mensajeria;  // IBusDeEventos y las hormonas
using Musa.Demo.Puertos;

namespace Musa.Demo.Aplicacion;

// Lo que llega de afuera (una pantalla, una API): solo datos, ids y cantidades. Un DTO de entrada.
// No es un Pedido: todavía nadie verificó que el cliente o los productos existan.
// Escena 14: cada línea pide una VARIANTE. Para los productos de siempre el id de su variante única es el mismo
// ProductoId, así que las solicitudes de las escenas 8, 10 y 12 no cambiaron ni un número.
// Escena 21: SucursalId y EmpleadoId son opcionales (null y null = pedido en línea). Las solicitudes de siempre no cambian.
public sealed record SolicitudPedido(int ClienteId, int? SucursalId, int? EmpleadoId,
                                     IReadOnlyList<(int VarianteId, int Cantidad)> Lineas,
                                     int? SubdivisionEnvioId = null); // dirección de envío, si el cliente la da

/// <summary>
/// Caso de uso "crear y enviar un pedido". Orquesta, no calcula:
///   - las reglas del pedido viven en Pedido (la célula),
///   - el descuento en CalculadoraDescuentos,
///   - guardar en IRepositorioPedidos,
///   - avisar a otros en IBusDeEventos.
/// Depende SOLO de abstracciones (inversión de dependencias): no sabe si el catálogo
/// es memoria o SQL Server, ni quién escucha sus eventos.
/// </summary>
// Constructor primario con un parámetro por renglón: se lee como la lista de lo que el caso de uso necesita.
// Todo son PUERTOS o piezas del dominio: ninguna clase de infraestructura.
public sealed class ServicioPedidos(
    ILectorCatalogo catalogo,
    ILectorVariantes variantes,
    IRepositorioPedidos repositorio,
    CalculadoraDescuentos descuentos,
    IBusDeEventos bus,
    ILectorGeografia geografia,
    TimeProvider reloj)
{
    // Task<Resultado<Pedido>>: asíncrono (lee el catálogo) y con respuesta de negocio: el pedido, o por qué no.
    public async Task<Resultado<Pedido>> CrearAsync(SolicitudPedido solicitud, CancellationToken ct = default)
    {
        using var tramo = Trazas.Fuente.StartActivity("crear pedido"); // escena 42: la raíz de la traza del pedido
        tramo?.SetTag("musa.cliente_id", solicitud.ClienteId);
        // Dos lecturas independientes de E/S → en paralelo, sin bloquear hilos.
        // Se ARRANCAN las dos (sin await) y después se espera a ambas: el tiempo total es el de la más lenta.
        var clientesTarea = catalogo.ClientesAsync(ct);
        var variantesTarea = variantes.VariantesAsync(ct);
        await Task.WhenAll(clientesTarea, variantesTarea);

        var cliente = clientesTarea.Result.FirstOrDefault(c => c.ClienteId == solicitud.ClienteId); // .Result es seguro: ya terminó
        if (cliente is null) return Resultado<Pedido>.Falla($"El cliente {solicitud.ClienteId} no existe.");
        // La misma regla que el constructor, pero aquí es de NEGOCIO: quien llama recibe un Resultado, no una excepción.
        if ((solicitud.SucursalId is null) != (solicitud.EmpleadoId is null))
            return Resultado<Pedido>.Falla("Un pedido de mostrador lleva sucursal y empleado; uno en línea, ninguno de los dos.");

        // Envío explícito o, si no lo hay, la subdivisión de la ciudad del cliente. Se guarda como foto.
        // ?? : si lo de la izquierda es null, usa lo de la derecha. ?. : si Resolver da null, todo da null.
        var subdivisionEnvio = solicitud.SubdivisionEnvioId
                               ?? (await geografia.ResolverAsync(cliente.PaisId, cliente.Ciudad, ct))?.SubdivisionId;

        // La célula nace aquí, con su identidad. Desde ahora, ella decide.
        var pedido = new Pedido(repositorio.SiguienteId(), cliente.ClienteId, solicitud.SucursalId,
                                solicitud.EmpleadoId, reloj.GetLocalNow().DateTime, subdivisionEnvio); // la hora la da el reloj inyectado

        // Deconstruir la tupla de cada línea en dos variables.
        foreach (var (varianteId, cantidad) in solicitud.Lineas)
        {
            var variante = variantesTarea.Result.FirstOrDefault(v => v.VarianteId == varianteId);
            if (variante is null) return Resultado<Pedido>.Falla($"La variante {varianteId} no existe.");

            var r = pedido.AgregarLinea(variante, cantidad); // el caso de uso PIDE; la célula decide
            if (!r.Exito) return Resultado<Pedido>.Falla(r.Error!); // ! : aquí Error no es null (Exito es false)
        }

        // La regla la elige la calculadora y la calcula la regla; el caso de uso solo las une.
        var regla = descuentos.ReglaPara(cliente.TipoClienteId);
        var descuento = regla.Calcular(pedido.SubtotalConMoneda); // escena 26 (R15): el descuento sabe en qué moneda calcula
        if (!descuento.Exito) return Resultado<Pedido>.Falla(descuento.Error!);
        var d = pedido.AplicarDescuento(descuento.Valor!.Monto);
        if (!d.Exito) return Resultado<Pedido>.Falla(d.Error!); // la membrana rechazó el descuento: no hay pedido
        tramo?.SetTag("musa.pedido_id", pedido.PedidoId);

        // Escena 27 · DC23: el pedido y su hormona se guardan juntos; publicar es un paso aparte que puede fallar sin perder nada.
        await repositorio.GuardarAsync(pedido, [new PedidoCreado(pedido.PedidoId, pedido.ClienteId, pedido.Total,
                                                                 pedido.SubdivisionEnvioId, pedido.Moneda)], ct);
        await repositorio.BandejaDeSalida.DespacharAsync(bus, ct); // intento inmediato; lo que no sale, sale en la próxima vuelta
        return Resultado<Pedido>.Ok(pedido);
    }

    /// <summary>El caso de uso de siempre: todo sale a la vez. Ahora también avisa por cada vendedor cuya parte salió.</summary>
    public Task<Resultado> EnviarAsync(int pedidoId, CancellationToken ct = default) =>
        DespacharAsync(pedidoId, p => p.Enviar(), ct);

    /// <summary>Escena 25 · R17: un vendedor despacha su parte. La hormona de siempre sale solo con la última parte.</summary>
    public Task<Resultado> EnviarSubPedidoAsync(int pedidoId, int vendedorId, CancellationToken ct = default) =>
        DespacharAsync(pedidoId, p => p.EnviarSubPedido(vendedorId), ct);

    // Func<Pedido, Resultado>: QUÉ mensaje se le manda a la célula lo decide quien llama; el resto (guardar, avisar) es común.
    private async Task<Resultado> DespacharAsync(int pedidoId, Func<Pedido, Resultado> despachar, CancellationToken ct)
    {
        using var tramo = Trazas.Fuente.StartActivity("despachar pedido");
        tramo?.SetTag("musa.pedido_id", pedidoId);
        var pedido = repositorio.Obtener(pedidoId);
        if (pedido is null) return Resultado.Falla($"El pedido {pedidoId} no existe.");

        // Quiénes ya habían salido ANTES del mensaje: así se avisa solo de las partes nuevas.
        var antes = pedido.SubPedidos.Where(s => s.Estado == EstadoPedido.Enviado).Select(s => s.VendedorId).ToHashSet();
        var r = despachar(pedido); // la célula decide si puede enviarse
        if (!r.Exito) return r;    // su «no» sale tal cual

        // Las hormonas se ARMAN primero (no se publican): List<IHormona> porque son de dos tipos distintos.
        List<IHormona> hormonas = [.. pedido.SubPedidos
            .Where(s => s.Estado == EstadoPedido.Enviado && !antes.Contains(s.VendedorId))
            .Select(s => new SubPedidoEnviado(pedido.PedidoId, pedido.ClienteId, s.VendedorId,
                [.. s.Lineas.Select(l => (l.VarianteId, l.Cantidad))]))];
        // La hormona de siempre, igual que antes, y solo cuando el pedido ENTERO salió.
        if (pedido.Estado == EstadoPedido.Enviado)
            hormonas.Add(new PedidoEnviado(pedido.PedidoId, pedido.ClienteId,
                [.. pedido.Lineas.Select(l => (l.ProductoId, l.Cantidad))],          // lo que los receptores viejos ya leían
                [.. pedido.Lineas.Select(l => (l.VarianteId, l.Cantidad))]));        // lo nuevo, agregado al final

        await repositorio.GuardarAsync(pedido, hormonas, ct);       // DC23: juntos
        await repositorio.BandejaDeSalida.DespacharAsync(bus, ct);  // y publicar, aparte
        return Resultado.Ok();
    }
}

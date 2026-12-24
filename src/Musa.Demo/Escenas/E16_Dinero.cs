// Escenas/E16_Dinero.cs · escena 16: un monto sin moneda es media verdad.
using Musa.Demo.Dominio;     // Dinero, IFuentePaises, Pedido, Variante
using Musa.Demo.Mensajeria;  // IBusDeEventos, AnaliticaVentas, PedidoCreado

namespace Musa.Demo.Escenas;

public sealed class E16_Dinero(IFuentePaises paises, IBusDeEventos bus, AnaliticaVentas analitica) : IEscena
{
    public int Numero => 16;
    public string Titulo => "Dinero con moneda: un monto sin moneda es media verdad";
    public string Idea => "Un decimal no sabe en qué moneda está. Dinero sí, y se niega a sumar monedas distintas: eso exige un tipo de cambio, no una suma.";
    public string Analogia => "Un número sin unidad es como una hormona sin receptor: llega, pero nadie sabe qué hacer con ella. 100 CLP y 100 USD no son la misma señal.";
    public (string, string) Entrevista => (
        "¿Por qué no usar decimal para el dinero?",
        "Porque decimal guarda la cantidad pero no la moneda, y el compilador te deja sumar dólares con pesos. Un value object Dinero "
        + "lleva la moneda, se niega a mezclarla (eso es un bug: lanza) y deja las reglas de negocio a la entidad (un pedido en CLP "
        + "rechaza una variante en USD con un Resultado). La conversión necesita un tipo de cambio externo que se guarda como foto de la venta.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · dónde vive dinero SIN moneda hoy");
        Ui.Info("Base Musa:  Productos.Precio, Pedidos.Total, DetallePedidos.PrecioUnitario (DECIMAL, sin columna de moneda)");
        Ui.Info("Código:     Pedido, Variante, descuentos, cargos de envío, Lealtad, Analítica y Ui (\"$\") usaban decimal");
        Ui.Info("Umbrales:   Corporativo «10 % desde 2,000», envío base 15, certificado 25, internacional 40, Lealtad «1 punto cada 100»");
        Ui.Nota("Pregunta abierta G6: ¿en qué moneda están los precios de Musa? Los CSV no lo dicen. Supuesto provisional, escrito: USD.");

        Ui.Paso("Lo que cada país usa (DatosPais de la escena 15)");
        foreach (var codigo in new[] { "AR", "CL", "EC" })
        {
            var p = await paises.ObtenerAsync(codigo, ct);
            if (p.Exito) Ui.Info($"{p.Valor!.Nombre,-10} {string.Join(", ", p.Valor.Monedas),-5} {(p.Valor.Monedas.Contains(Dinero.MonedaBase) ? "= moneda base: sin conversión" : "≠ moneda base: cobrar ahí exige tipo de cambio")}");
        }

        Ui.Paso("Dos fallas distintas, dos respuestas distintas");
        // _ = …: se descarta el resultado; solo interesa ver que la suma lanza.
        try { _ = Dinero.EnBase(10m) + new Dinero(10m, "CLP"); }
        catch (InvalidOperationException ex) { Ui.Mal($"Bug (lanza):          10 USD + 10 CLP → {ex.Message}"); }

        var pedido = new Pedido(906, 2, 4, 4, DateTime.Now, moneda: "CLP");
        var bloc = Variante.Unica(new Producto(22, "MAT-003", "Bloc de Acuarela 300 g A4", 4, 22.99m, 180));
        Ui.Mal($"Negocio (Resultado):  pedido en CLP + bloc en USD → {pedido.AgregarLinea(bloc, 1).Error}");
        var lamina = new Variante(2001, 37, "ILUS-002-CL", "Lámina Flora Andina", Variante.SinAtributos, 32000m, 10, "CLP");
        pedido.AgregarLinea(lamina, 2);
        Ui.Ok($"Negocio (Resultado):  pedido en CLP + lámina en CLP → aceptada · total {Ui.Dinero(pedido.TotalConMoneda)}");
        Ui.Nota("La lámina en CLP es un EJEMPLO: Musa no tiene listas de precio por moneda. Su precio vendría de un tipo de cambio (ente externo) congelado como foto.");

        Ui.Paso("La hormona crece: PedidoCreado.Moneda, opcional y al final");
        await bus.PublicarAsync(new PedidoCreado(pedido.PedidoId, pedido.ClienteId, pedido.Total, null, pedido.Moneda), ct);
        await bus.EsperarInactivoAsync(ct);
        Ui.Info("Notificaciones nombró la moneda y Analítica abrió un total aparte:");
        foreach (var (ubicacion, n, total) in analitica.Resumen())
            Ui.Info($"   {ubicacion,-52} {n,3} pedidos  {Ui.Dinero(total),14}");
        Ui.Nota("Lealtad (suscrita solo si corriste la escena 10) no regala 640 puntos por 64,000 CLP: lo fija DineroTests.");
        Ui.Nota("Un evento viejo, sin moneda, se lee en la moneda base: ningún receptor tuvo que cambiar de golpe.");
    }
}

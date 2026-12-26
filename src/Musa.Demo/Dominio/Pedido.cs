// Dominio/Pedido.cs · la célula viva de Musa: un pedido y sus líneas (tablas Pedidos + DetallePedidos).
namespace Musa.Demo.Dominio;

// enum: un conjunto cerrado de valores con nombre. Un pedido está en uno, y solo uno, de estos estados.
public enum EstadoPedido { EnProceso, Enviado, Completado, Cancelado }

// Subtotal es una propiedad calculada dentro del record: cantidad × precio, siempre al día.
/// <summary>
/// Una fila de DetallePedidos. Guarda el PrecioUnitario del momento (no el Precio actual).
/// Escena 14: la línea es de una VARIANTE. Descripcion es la foto de la variante vendida;
/// ProductoId se conserva a propósito para que "ventas por producto" no necesite un join.
/// Escena 17: VendedorId es foto de quién vendió la línea (opcional y al final: las de siempre son de Musa).
/// Escena 18: EjemplarId dice QUÉ unidad física se vendió (nulo en las líneas fungibles de siempre).
/// Escena 23: NegociacionId dice de qué acuerdo salió el precio (nulo = precio de lista, el caso de siempre).
/// </summary>
public sealed record DetallePedido(int ProductoId, int VarianteId, string Descripcion, int Cantidad, decimal PrecioUnitario,
                                   int VendedorId = Vendedor.MusaId, int? EjemplarId = null, int? NegociacionId = null)
{
    public decimal Subtotal => Cantidad * PrecioUnitario;
}

// Lo que viaja con el aviso «cambié de estado». ": EventArgs" HEREDA de la clase base de .NET para datos de un evento.
public sealed class EstadoCambiadoEventArgs(EstadoPedido anterior, EstadoPedido nuevo) : EventArgs
{
    public EstadoPedido Anterior { get; } = anterior;
    public EstadoPedido Nuevo { get; } = nuevo;
}

// Constructor primario (C# 12): los parámetros entre paréntesis existen en toda la clase.
// sealed: nadie hereda de Pedido, así la membrana no se puede saltar con una subclase.
/// <summary>
/// La célula de Musa (Alan Kay). El estado vive detrás de la membrana:
/// nadie escribe Estado, Descuento ni las líneas directamente; solo se envían mensajes
/// (AgregarLinea, AplicarDescuento, Enviar, Completar, Cancelar) y la célula decide.
/// </summary>
// Escena 21: int? (Nullable<int>) en sucursal y empleado. Un int entra donde se espera int? (conversión implícita),
// así que nadie que ya crea pedidos tuvo que cambiar.
public sealed class Pedido(int pedidoId, int clienteId, int? sucursalId, int? empleadoId, DateTime fechaPedido,
                          int? subdivisionEnvioId = null, string moneda = Dinero.MonedaBase)
{
    /// <summary>
    /// Escena 21 · cierra R16. Un pedido de MOSTRADOR (los de siempre) tiene sucursal y empleado; uno EN LÍNEA no tiene ninguno.
    /// Tener uno sin el otro es un error de programación, como el CHECK que lo prohibiría en la base.
    /// </summary>
    // Un método de FÁBRICA estático: el nombre dice la intención (EnLinea) en vez de dos null sueltos.
    public static Pedido EnLinea(int pedidoId, int clienteId, DateTime fechaPedido, int? subdivisionEnvioId = null,
                                 string moneda = Dinero.MonedaBase) =>
        new(pedidoId, clienteId, null, null, fechaPedido, subdivisionEnvioId, moneda);

    // El citoplasma: la lista real es privada. readonly impide reemplazar la lista (no agregarle).
    // [] es una colección vacía (C# 12); que es una List lo dice la declaración.
    private readonly List<DetallePedido> _lineas = [];
    private readonly Dictionary<int, EstadoPedido> _estadoSub = []; // escena 25: el estado de cada vendedor (R17)

    // Identidad: se fija al nacer y no cambia nunca ({ get; } sin set).
    public int PedidoId { get; } = pedidoId;
    public int ClienteId { get; } = clienteId;
    // La regla «los dos o ninguno», en el inicializador: ?: elige y «throw» es una expresión (C# 7). (a is null) == (b is null):
    // verdadero si los dos faltan o los dos están.
    public int? SucursalId { get; } = (sucursalId is null) == (empleadoId is null)
        ? sucursalId
        : throw new ArgumentException("Un pedido lleva sucursal Y empleado (mostrador) o ninguno de los dos (en línea).");
    public int? EmpleadoId { get; } = empleadoId;
    // Una propiedad calculada (=>): se evalúa cada vez que se lee, no guarda nada.
    public bool EsDeMostrador => SucursalId is not null;
    public DateTime FechaPedido { get; } = fechaPedido;

    /// <summary>
    /// Foto de dónde se entrega, tomada al crear el pedido (como PrecioUnitario en el Ej. 39).
    /// Si el cliente se muda después, la venta histórica NO se mueve con él.
    /// </summary>
    public int? SubdivisionEnvioId { get; } = subdivisionEnvioId;

    /// <summary>
    /// Escena 16 · la moneda del pedido es una foto, como el precio: se fija al crearlo y todas sus líneas la comparten.
    /// Opcional y al final del constructor: los pedidos de siempre quedan en la moneda base.
    /// </summary>
    public string Moneda { get; } = new Dinero(0m, moneda).Moneda; // valida el código ISO al nacer

    // La membrana: todos pueden LEER el estado; solo la propia célula lo cambia (private set).
    public EstadoPedido Estado { get; private set; } = EstadoPedido.EnProceso;
    public decimal Descuento { get; private set; }
    // Hacia afuera, una vista de solo lectura: quien la reciba no puede hacer .Add().
    public IReadOnlyList<DetallePedido> Lineas => _lineas.AsReadOnly();
    // Calculadas: no se guardan, se deducen cada vez, así nunca quedan desactualizadas.
    public decimal Subtotal => _lineas.Sum(l => l.Subtotal);
    public decimal Total => Subtotal - Descuento;
    // Las mismas cuentas, con su moneda: quien las lea ya no tiene que adivinarla.
    public Dinero SubtotalConMoneda => new(Subtotal, Moneda);
    public Dinero TotalConMoneda => new(Total, Moneda);

    /// <summary>Escena 17: el pedido visto por vendedor. Hoy siempre hay uno solo: el de Musa.
    /// Escena 25: cada sub-pedido lleva su propio estado; el del pedido es la suma de los suyos.</summary>
    // Calculada, como Subtotal: se agrupan las líneas por vendedor cada vez que se pide. Nada que mantener sincronizado.
    public IReadOnlyList<SubPedido> SubPedidos =>
        [.. _lineas.GroupBy(l => l.VendedorId).OrderBy(g => g.Key)
                   // GetValueOrDefault: un vendedor que todavía no despachó está EnProceso (no hace falta guardarlo).
                   .Select(g => new SubPedido(g.Key, g.ToList(), new Dinero(g.Sum(l => l.Subtotal), Moneda),
                                              _estadoSub.GetValueOrDefault(g.Key, EstadoPedido.EnProceso)))];

    /// <summary>Ya salió la parte de algún vendedor, pero no todas: el pedido sigue EnProceso y ya no admite cambios.</summary>
    public bool EnviadoEnParte => Estado == EstadoPedido.EnProceso && _estadoSub.Values.Any(e => e == EstadoPedido.Enviado);

    /// <summary>Lo único que un vendedor puede ver del pedido: su parte. Nunca las líneas de otro vendedor.</summary>
    public SubPedido? SubPedidoDe(int vendedorId) => SubPedidos.FirstOrDefault(s => s.VendedorId == vendedorId);

    // event: desde afuera solo se puede suscribir (+=) o desuscribir (-=); dispararlo, solo Pedido.
    // EventHandler<T> es la firma estándar de .NET: (quién avisa, qué pasó). El ? dice que puede no haber nadie.
    /// <summary>Hormona local: avisa a quien esté suscrito, sin saber quién es.</summary>
    public event EventHandler<EstadoCambiadoEventArgs>? EstadoCambiado;

    // Cada mensaje responde Resultado: la membrana dice «sí» o «no, porque…».
    /// <summary>El mensaje de siempre. La membrana lo traduce a la variante única: quien lo envía no cambia.</summary>
    // Una sobrecarga: mismo nombre, otro tipo de parámetro. C# elige cuál según lo que le pases.
    public Resultado AgregarLinea(Producto producto, int cantidad) => AgregarLinea(Variante.Unica(producto), cantidad);

    public Resultado AgregarLinea(Variante variante, int cantidad)
    {
        // Guardas: primero todo lo que hace decir «no»; así el camino feliz queda limpio abajo.
        if (Cerrado() is { } cerrado) return cerrado;
        if (cantidad <= 0)
            return Resultado.Falla($"Cantidad inválida ({cantidad}) para «{variante.NombreProducto}».");
        if (variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» se vende por ejemplar: cada unidad es una obra distinta (AgregarEjemplar).");
        // Regla de NEGOCIO (no un bug): responde Resultado. Mezclar monedas en un pedido exigiría un tipo de cambio.
        // «is { } distinta»: si MonedaDistinta devolvió algo (no null), lo saca en «distinta» y lo devuelve.
        if (MonedaDistinta(variante) is { } distinta) return distinta;

        // ¿Ya había una línea de esa VARIANTE? Se suma la cantidad en vez de duplicar la línea.
        // Antes se juntaba por ProductoId: el A4 y el A3 del mismo bloc habrían sido UNA línea.
        // «&& l.EjemplarId is null»: una línea de ejemplar nunca acumula cantidad; las fungibles sí.
        // «&& l.NegociacionId is null» (escena 23): una unidad a precio de lista nunca se suma a una línea negociada.
        var i = _lineas.FindIndex(l => l.VarianteId == variante.VarianteId && l.EjemplarId is null && l.NegociacionId is null);
        if (i >= 0)
            _lineas[i] = _lineas[i] with { Cantidad = _lineas[i].Cantidad + cantidad }; // with: una copia con un cambio
        else
            _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, variante.Descripcion,
                                          cantidad, variante.Precio, variante.VendedorId)); // el precio de HOY queda congelado
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 18 · un ejemplar concreto: siempre una línea propia, cantidad 1, nunca dos veces el mismo.
    /// Que nadie MÁS lo tenga no lo puede saber el pedido: eso lo garantiza la reserva (ServicioEjemplares).
    /// </summary>
    public Resultado AgregarEjemplar(Variante variante, Ejemplar ejemplar)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (!variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» no se vende por ejemplar: usa AgregarLinea.");
        if (ejemplar.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} no es de «{variante.Descripcion}».");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (_lineas.Any(l => l.EjemplarId == ejemplar.EjemplarId))
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} ya está en este pedido.");

        // La descripción lleva la numeración: «… · 3/5». Es la foto de QUÉ obra se vendió.
        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, $"{variante.Descripcion} · {ejemplar.Numeracion}",
                                      1, variante.Precio, variante.VendedorId, ejemplar.EjemplarId));
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 23 · una línea a precio NEGOCIADO. La membrana exige que el acuerdo sea de este cliente, de esta variante,
    /// que no haya vencido y que no se use dos veces en el pedido. El precio acordado queda como foto en PrecioUnitario,
    /// así que la comisión (escena 17) y el total se calculan sobre él sin cambiar nada más.
    /// </summary>
    public Resultado AgregarAcordado(Variante variante, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (acuerdo.ClienteId != ClienteId)
            return Resultado.Falla("Ese precio se acordó con otro cliente.");
        if (acuerdo.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El acuerdo no es para «{variante.Descripcion}».");
        if (ahora >= acuerdo.Vence)
            return Resultado.Falla("El precio acordado ya venció.");
        if (variante.PorEjemplar)
            return Resultado.Falla("Un ejemplar negociado entra junto con su reserva: AgregarEjemplarAcordado (escena 31).");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (acuerdo.Precio.Moneda != Moneda || acuerdo.Precio.Monto <= 0 || acuerdo.Precio.Monto > variante.Precio)
            return Resultado.Falla("El precio acordado no es válido para esta variante.");
        if (_lineas.Any(l => l.NegociacionId == acuerdo.NegociacionId))
            return Resultado.Falla("Ese acuerdo ya se usó en este pedido.");

        // Argumento con nombre (NegociacionId: …): se salta EjemplarId, que queda en su valor por defecto (null).
        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId, $"{variante.Descripcion} · precio acordado",
                                      1, acuerdo.Precio.Monto, variante.VendedorId, NegociacionId: acuerdo.NegociacionId));
        return Resultado.Ok();
    }

    // La membrana de las tres formas de agregar, en un solo lugar: cerrado, o ya salió una parte. ?: encadenado.
    private Resultado? Cerrado() =>
        Estado != EstadoPedido.EnProceso ? Resultado.Falla($"El pedido ya está {Estado}: no acepta más líneas.")
        : EnviadoEnParte ? Resultado.Falla("Ya salió parte del pedido: no acepta más líneas.")
        : null;

    /// <summary>
    /// Escena 31 · una pieza ÚNICA a precio acordado: lo de AgregarEjemplar (un ejemplar concreto, cantidad 1, nunca dos
    /// veces) más lo de AgregarAcordado (este cliente, esta variante, vigente, en la moneda, sin pasar la lista, una vez).
    /// Que nadie más tenga la obra lo garantiza la reserva (ServicioPiezaNegociada), no el pedido.
    /// </summary>
    public Resultado AgregarEjemplarAcordado(Variante variante, Ejemplar ejemplar, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        if (Cerrado() is { } cerrado) return cerrado;
        if (!variante.PorEjemplar)
            return Resultado.Falla($"«{variante.Descripcion}» no se vende por ejemplar: usa AgregarAcordado.");
        if (ejemplar.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} no es de «{variante.Descripcion}».");
        if (acuerdo.ClienteId != ClienteId)
            return Resultado.Falla("Ese precio se acordó con otro cliente.");
        if (acuerdo.VarianteId != variante.VarianteId)
            return Resultado.Falla($"El acuerdo no es para «{variante.Descripcion}».");
        if (ahora >= acuerdo.Vence)
            return Resultado.Falla("El precio acordado ya venció.");
        if (MonedaDistinta(variante) is { } distinta) return distinta;
        if (acuerdo.Precio.Moneda != Moneda || acuerdo.Precio.Monto <= 0 || acuerdo.Precio.Monto > variante.Precio)
            return Resultado.Falla("El precio acordado no es válido para esta variante.");
        if (_lineas.Any(l => l.EjemplarId == ejemplar.EjemplarId))
            return Resultado.Falla($"El ejemplar {ejemplar.Numeracion} ya está en este pedido.");
        if (_lineas.Any(l => l.NegociacionId == acuerdo.NegociacionId))
            return Resultado.Falla("Ese acuerdo ya se usó en este pedido.");

        // La línea lleva las DOS fotos: qué ejemplar (EjemplarId) y de qué acuerdo salió el precio (NegociacionId).
        _lineas.Add(new DetallePedido(variante.ProductoId, variante.VarianteId,
                                      $"{variante.Descripcion} · {ejemplar.Numeracion} · precio acordado", 1, acuerdo.Precio.Monto,
                                      variante.VendedorId, ejemplar.EjemplarId, acuerdo.NegociacionId));
        return Resultado.Ok();
    }

    // La regla de la moneda, en un solo lugar: la usan AgregarLinea y (desde el paso 5) AgregarEjemplar.
    private Resultado? MonedaDistinta(Variante variante) => variante.Moneda == Moneda
        ? null
        : Resultado.Falla($"«{variante.Descripcion}» está en {variante.Moneda} y el pedido en {Moneda}: "
                          + "no se mezclan monedas sin un tipo de cambio.");

    public Resultado AplicarDescuento(decimal monto)
    {
        if (Estado != EstadoPedido.EnProceso || EnviadoEnParte)
            return Resultado.Falla("Solo se descuenta un pedido en proceso.");
        // {monto:N2}: el número con separador de miles y 2 decimales.
        if (monto < 0 || monto > Subtotal)
            return Resultado.Falla($"Descuento ${monto:N2} fuera de rango (0 – ${Subtotal:N2}).");
        Descuento = monto; // solo aquí adentro se puede escribir: private set
        return Resultado.Ok();
    }

    // El ciclo de vida: EnProceso → Enviado → Completado.
    /// <summary>El mensaje de siempre: envía lo que falte, de todos los vendedores a la vez. Con un solo vendedor es lo de antes.</summary>
    public Resultado Enviar()
    {
        if (_lineas.Count == 0) return Resultado.Falla("Un pedido sin líneas no se puede enviar.");
        // El mismo mensaje de error que daba Transicion: la caracterización (paso 1) lo exige palabra por palabra.
        if (Estado != EstadoPedido.EnProceso)
            return Resultado.Falla($"Solo un pedido {EstadoPedido.EnProceso} pasa a {EstadoPedido.Enviado} (este está {Estado}).");
        foreach (var sub in SubPedidos.Where(s => s.Estado == EstadoPedido.EnProceso))
            _estadoSub[sub.VendedorId] = EstadoPedido.Enviado;
        CambiarA(EstadoPedido.Enviado);
        return Resultado.Ok();
    }

    /// <summary>
    /// Escena 25 · cierra R17. Cada vendedor despacha SU parte cuando la tiene lista. El pedido pasa a Enviado (y la hormona
    /// de siempre puede salir) solo cuando salió la última parte: lo que significaba "Enviado" no cambia.
    /// </summary>
    public Resultado EnviarSubPedido(int vendedorId)
    {
        if (Estado != EstadoPedido.EnProceso) return Resultado.Falla($"El pedido ya está {Estado}.");
        // «is not { } sub»: si SubPedidoDe dio null, falla; si no, lo saca en «sub».
        if (SubPedidoDe(vendedorId) is not { } sub) return Resultado.Falla($"El pedido no tiene nada del vendedor #{vendedorId}.");
        if (sub.Estado != EstadoPedido.EnProceso) return Resultado.Falla($"La parte del vendedor #{vendedorId} ya está {sub.Estado}.");

        _estadoSub[vendedorId] = EstadoPedido.Enviado;
        // El estado del pedido se DERIVA: pasa a Enviado (y dispara EstadoCambiado) solo con la última parte.
        if (SubPedidos.All(s => s.Estado == EstadoPedido.Enviado)) CambiarA(EstadoPedido.Enviado);
        return Resultado.Ok();
    }

    public Resultado Completar()
    {
        var r = Transicion(EstadoPedido.Enviado, EstadoPedido.Completado);
        if (r.Exito) MarcarTodos(EstadoPedido.Completado);
        return r;
    }

    // Se cancela desde EnProceso o Enviado. «is A or B»: un patrón que compara con varios valores.
    public Resultado Cancelar()
    {
        if (Estado is EstadoPedido.Completado or EstadoPedido.Cancelado)
            return Resultado.Falla($"No se puede cancelar un pedido {Estado}.");
        if (EnviadoEnParte) // devolver una parte es un reembolso parcial: un movimiento nuevo, no borrar lo que salió (pendiente)
            return Resultado.Falla("Ya salió parte del pedido: no se cancela entero (reembolso parcial, pendiente).");
        MarcarTodos(EstadoPedido.Cancelado);
        CambiarA(EstadoPedido.Cancelado);
        return Resultado.Ok();
    }

    // Distinct: un vendedor con varias líneas se marca una vez. Lo usan Cancelar y (desde el paso 8) Completar.
    private void MarcarTodos(EstadoPedido estado)
    {
        foreach (var vendedorId in _lineas.Select(l => l.VendedorId).Distinct()) _estadoSub[vendedorId] = estado;
    }

    // private: la regla «solo se pasa de A a B» se escribe una vez. Desde la escena 25 la usa Completar (Enviar despacha por partes).
    private Resultado Transicion(EstadoPedido desde, EstadoPedido hacia)
    {
        if (Estado != desde)
            return Resultado.Falla($"Solo un pedido {desde} pasa a {hacia} (este está {Estado}).");
        CambiarA(hacia);
        return Resultado.Ok();
    }

    // El ÚNICO lugar que escribe Estado, y por eso el único que avisa.
    private void CambiarA(EstadoPedido nuevo)
    {
        var anterior = Estado;
        Estado = nuevo;
        EstadoCambiado?.Invoke(this, new EstadoCambiadoEventArgs(anterior, nuevo)); // ?.: si nadie escucha, no hace nada
    }
}

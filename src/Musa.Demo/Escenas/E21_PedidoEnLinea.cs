// Escenas/E21_PedidoEnLinea.cs · escena 21: vender sin local ni empleado, sin perder ventas en los reportes.
using Musa.Demo.Aplicacion;  // ServicioPedidos, SolicitudPedido, ReporteVentasPorSucursal
using Musa.Demo.Datos;       // ILectorCatalogo, ILectorVariantes, IRepositorioPedidos
using Musa.Demo.Dominio;     // Pedido, Variante

namespace Musa.Demo.Escenas;

public sealed class E21_PedidoEnLinea(ServicioPedidos pedidos, ILectorVariantes lectorVariantes) : IEscena
{
    public int Numero => 21;
    public string Titulo => "Pedidos en línea: sin sucursal ni empleado, sin desaparecer de los reportes (R16)";
    public string Idea => "La base suponía que toda venta ocurre en un local con un empleado. Se relaja con una regla clara (los dos o ninguno) y se protegen los reportes.";
    public string Analogia => "Una célula que también absorbe por difusión, sin transportador: la señal entra igual, y quien la mide no puede contar solo lo que pasó por la proteína.";
    public (string, string) Entrevista => (
        "Una columna NOT NULL tiene que volverse opcional. ¿Qué te preocupa?",
        "Menos la columna que lo que depende de ella. Pongo una regla explícita (sucursal y empleado van juntos o no va ninguno: un CHECK) "
        + "y reviso los reportes: un INNER JOIN con Sucursales hace desaparecer los pedidos en línea sin dar ningún error. "
        + "Los paso a LEFT JOIN con una fila propia y lo vigilo con una prueba: la suma del reporte es la suma de los pedidos.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · el supuesto «siempre vende Musa en un local»");
        Ui.Info("Base:    Pedidos.SucursalID y Pedidos.EmpleadoID son NOT NULL (los 200 pedidos de Musa los tienen)");
        Ui.Info("Código:  Pedido(int sucursalId, int empleadoId) · SolicitudPedido igual · escena 13: ventas por rama del organigrama");
        Ui.Nota("Un pedido en línea a una galería (escena 17) no ocurre en ningún local ni lo registra un empleado de Musa.");

        Ui.Paso("Caso más simple: los pedidos de siempre son de mostrador");
        var deMostrador = await pedidos.CrearAsync(new SolicitudPedido(8, 4, 4, [(22, 1)]), ct);
        Ui.Ok($"Pedido #{deMostrador.Valor!.PedidoId} · sucursal {deMostrador.Valor.SucursalId} · empleado {deMostrador.Valor.EmpleadoId} · mostrador: {deMostrador.Valor.EsDeMostrador}");

        Ui.Paso("Nuevo: un pedido en línea (sucursal y empleado nulos, los dos)");
        var enLinea = await pedidos.CrearAsync(new SolicitudPedido(6, null, null, [(2, 1), (33, 1)]), ct);
        Ui.Ok($"Pedido #{enLinea.Valor!.PedidoId} · sucursal — · empleado — · mostrador: {enLinea.Valor.EsDeMostrador} · total {Ui.Dinero(enLinea.Valor.TotalConMoneda)}");
        var mitad = await pedidos.CrearAsync(new SolicitudPedido(6, 4, null, [(2, 1)]), ct);
        Ui.Mal($"Sucursal sin empleado → {mitad.Error}");
        // _ = : se descarta el pedido; solo interesa ver que el constructor lanza.
        try { _ = new Pedido(999, 6, 4, null, DateTime.Now); }
        catch (ArgumentException ex) { Ui.Mal($"new Pedido(… sucursal 4, empleado null …) → lanza: {ex.Message}"); }
        Ui.Nota("En el caso de uso es una regla de negocio (Resultado); en el constructor, un error de programación (lanza), como un CHECK.");

        Ui.Paso("Y con una galería: en línea es la forma natural");
        var variantes = (await lectorVariantes.VariantesAsync(ct)).ToDictionary(v => v.VarianteId);
        var mixto = Pedido.EnLinea(912, 8, DateTime.Now);
        mixto.AgregarLinea(variantes[22], 1);
        mixto.AgregarLinea(new Variante(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
            new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2), 1);
        Ui.Ok($"Pedido.EnLinea #{mixto.PedidoId}: {mixto.SubPedidos.Count} sub-pedidos (Musa y la galería de ejemplo), sin local ni empleado");
    }
}

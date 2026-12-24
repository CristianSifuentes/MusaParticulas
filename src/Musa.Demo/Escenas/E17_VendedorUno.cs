// Escenas/E17_VendedorUno.cs · escena 17: de tienda a plataforma sin reescribir el pedido.
using Musa.Demo.Datos;     // ILectorVendedores, ILectorVariantes, VendedoresEnMemoria
using Musa.Demo.Dominio;   // Vendedor, Pedido, SubPedido, Variante

namespace Musa.Demo.Escenas;

public sealed class E17_VendedorUno(ILectorVendedores lectorVendedores, ILectorVariantes lectorVariantes) : IEscena
{
    public int Numero => 17;
    public string Titulo => "Musa, vendedor #1: de tienda a plataforma sin reescribir el pedido";
    public string Idea => "Una plataforma tiene tres partes: comprador, vendedor y Musa. Lo de hoy es el caso más simple: un solo vendedor, Musa.";
    public string Analogia => "Endosimbiosis: las mitocondrias conservan su propio ADN dentro de la célula anfitriona. Cada galería conserva lo suyo; solo intercambian por la membrana.";
    public (string, string) Entrevista => (
        "Tu e-commerce quiere ser marketplace. ¿Reescribes el pedido?",
        "No. Agrego el vendedor y hago que mi tienda sea el vendedor #1: todo lo existente le pertenece y no cambia de significado. "
        + "El cliente paga un pedido; cada vendedor ve y prepara solo su sub-pedido. La comisión es el nuevo modelo de negocio, "
        + "y comisión + lo que se liquida suma exactamente el subtotal. La liquidación mueve dinero de terceros: va al final, con aprobación humana.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var vendedores = (await lectorVendedores.VendedoresAsync(ct)).ToDictionary(v => v.VendedorId);
        var variantes = (await lectorVariantes.VariantesAsync(ct)).ToDictionary(v => v.VarianteId);

        Ui.Paso("Caso más simple: todo lo que existe es del vendedor #1");
        Ui.Info($"{variantes.Count} variantes · {variantes.Values.Count(v => v.VendedorId == Vendedor.MusaId)} son de «{vendedores[Vendedor.MusaId].Nombre}» (comisión {vendedores[Vendedor.MusaId].TasaComision:P0})");
        var deSiempre = new Pedido(907, 8, 4, 4, DateTime.Now);
        deSiempre.AgregarLinea(variantes[22], 2);
        deSiempre.AgregarLinea(variantes[1], 1);
        var unico = UnSoloSubPedido(deSiempre.SubPedidos);
        Ui.Ok($"Un pedido de siempre → {deSiempre.SubPedidos.Count} sub-pedido, de {vendedores[unico.VendedorId].Nombre}, por {Ui.Dinero(unico.Subtotal)} = el total de siempre");
    }

    // Una guarda que se dice en voz alta: si un pedido de siempre tuviera dos sub-pedidos, el «caso más simple» sería mentira.
    private static SubPedido UnSoloSubPedido(IReadOnlyList<SubPedido> subPedidos) =>
        subPedidos.Count == 1 ? subPedidos[0] : throw new InvalidOperationException("Un pedido de siempre debería tener un solo sub-pedido.");
}

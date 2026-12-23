// tests/Musa.Demo.Tests/VarianteTests.cs · lo nuevo funciona Y lo viejo sigue significando lo mismo.
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>Funciones de aptitud de la escena 14: lo nuevo funciona Y lo viejo sigue significando lo mismo.</summary>
public class VarianteTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly VariantesEnMemoria Variantes = new(Catalogo);
    private static readonly DateTime Fecha = new(2026, 12, 19);

    private static async Task<Variante> VarianteAsync(int id) =>
        (await Variantes.VariantesAsync()).Single(v => v.VarianteId == id);

    [Fact]
    public async Task El_mensaje_viejo_produce_una_linea_cuya_variante_hereda_el_id()
    {
        var oleo = (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == 1);
        var pedido = new Pedido(901, 1, 1, 1, Fecha);

        pedido.AgregarLinea(oleo, 1);

        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(1, linea.VarianteId);
        Assert.Equal(oleo.Precio, linea.PrecioUnitario);
    }

    [Fact]
    public async Task Dos_formatos_del_mismo_producto_son_dos_lineas()
    {
        var pedido = new Pedido(902, 1, 1, 1, Fecha);

        pedido.AgregarLinea(await VarianteAsync(22), 1);   // A4
        pedido.AgregarLinea(await VarianteAsync(1001), 1); // A3

        Assert.Equal(2, pedido.Lineas.Count);              // antes se habrían fusionado en una
        Assert.All(pedido.Lineas, l => Assert.Equal(22, l.ProductoId));
        Assert.Equal(22.99m + 34.99m, pedido.Subtotal);
    }

    [Fact]
    public async Task Mensaje_viejo_y_variante_heredada_son_la_misma_linea()
    {
        var bloc = (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == 22);
        var pedido = new Pedido(903, 1, 1, 1, Fecha);

        pedido.AgregarLinea(bloc, 1);                    // como en las escenas 1 y 2
        pedido.AgregarLinea(await VarianteAsync(22), 2); // como en la escena 14

        Assert.Equal(3, Assert.Single(pedido.Lineas).Cantidad);
    }

    [Fact]
    public async Task La_linea_guarda_la_foto_de_la_variante()
    {
        var pedido = new Pedido(904, 1, 1, 1, Fecha);
        pedido.AgregarLinea(await VarianteAsync(1003), 1);

        Assert.Equal("Óleo Atardecer en los Andes (edición: lámina giclée A3)", Assert.Single(pedido.Lineas).Descripcion);
    }
}

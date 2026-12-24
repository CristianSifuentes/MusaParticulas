// tests/Musa.Demo.Tests/EjemplarTests.cs · una obra única nunca está en dos pedidos activos.
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 18. La invariante más delicada del arte:
/// una obra única nunca está en dos pedidos activos, ni siquiera con muchos compradores a la vez.
/// </summary>
public class EjemplarTests
{
    // Ejemplos (no son datos de Musa): una acuarela original única y una foto en edición de 5.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Foto = new(1005, 15, "FOTO-001-ED5", "Fotografía Salar de Uyuni",
        new Dictionary<string, string> { ["edición"] = "numerada de 5, firmada" }, 599.99m, 5, PorEjemplar: true);
    private static readonly IReadOnlyList<Ejemplar> EdicionDe5 = Ejemplar.Edicion(5101, 1005, 5);

    private static Pedido NuevoPedido(int id, string moneda = Dinero.MonedaBase) =>
        new(id, 8, 4, 4, new DateTime(2026, 12, 19), moneda: moneda);

    [Fact] // Caso más simple: lo de siempre es fungible
    public async Task Las_variantes_de_siempre_no_se_venden_por_ejemplar() =>
        Assert.All(await new VariantesEnMemoria(new CatalogoEnMemoria(TimeSpan.Zero)).VariantesAsync(), v => Assert.False(v.PorEjemplar));

    [Fact]
    public void Una_variante_por_ejemplar_no_se_vende_como_contador()
    {
        var r = NuevoPedido(1).AgregarLinea(Acuarela, 1);

        Assert.False(r.Exito);
        Assert.Contains("se vende por ejemplar", r.Error);
    }

    [Fact]
    public void El_mismo_ejemplar_no_entra_dos_veces_y_no_se_mezcla_con_otra_variante()
    {
        var pedido = NuevoPedido(2);

        Assert.True(pedido.AgregarEjemplar(Foto, EdicionDe5[2]).Exito);
        Assert.False(pedido.AgregarEjemplar(Foto, EdicionDe5[2]).Exito);
        Assert.False(pedido.AgregarEjemplar(Acuarela, EdicionDe5[0]).Exito);
        Assert.Equal("Fotografía Salar de Uyuni (edición: numerada de 5, firmada) · 3/5", Assert.Single(pedido.Lineas).Descripcion);
    }

    [Fact]
    public void Dos_ejemplares_de_la_misma_edicion_son_dos_lineas_de_cantidad_1()
    {
        var pedido = NuevoPedido(3);
        pedido.AgregarEjemplar(Foto, EdicionDe5[0]);
        pedido.AgregarEjemplar(Foto, EdicionDe5[1]);

        Assert.Equal(2, pedido.Lineas.Count);
        Assert.All(pedido.Lineas, l => Assert.Equal(1, l.Cantidad));
        Assert.Equal([5101, 5102], pedido.Lineas.Select(l => l.EjemplarId!.Value));
    }
}

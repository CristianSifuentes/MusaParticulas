// tests/Musa.Demo.Tests/NegociacionTests.cs · una conversación con reglas y un acuerdo que el pedido valida.
using System.Reflection;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 23. Sin caracterización nueva: comprar a precio de lista sigue siendo
/// AgregarLinea, y las 105 pruebas anteriores no cambian.
/// </summary>
public class NegociacionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva",
        new Dictionary<string, string> { ["presentación"] = "enmarcada" }, 189.99m, 3, VendedorId: 2);
    private static Dinero D(decimal m) => Dinero.EnBase(m);

    // Piso secreto de 160 sobre una lista de 189.99, 48 horas para negociar.
    private static Negociacion Abrir(int tope = 3) =>
        Negociacion.Abrir(1, 8, Enmarcada, D(160m), T0, TimeSpan.FromHours(48), tope).Valor!;

    [Fact]
    public void Una_negociacion_completa_produce_un_acuerdo()
    {
        var n = Abrir();
        Assert.True(n.Ofertar(D(140m), T0).Exito);
        Assert.True(n.Contraofertar(D(175m), T0.AddMinutes(5)).Exito);
        Assert.True(n.Ofertar(D(165m), T0.AddMinutes(9)).Exito);

        var acuerdo = n.Aceptar(Parte.Vendedor, T0.AddMinutes(10));

        Assert.True(acuerdo.Exito, acuerdo.Error);
        Assert.Equal(D(165m), acuerdo.Valor!.Precio);
        Assert.Equal(EstadoNegociacion.Aceptada, n.Estado);
        Assert.Equal(T0.AddMinutes(10) + Negociacion.VigenciaDelAcuerdo, acuerdo.Valor.Vence);
    }

    [Theory] // La membrana
    [InlineData(200)]  // más que la lista
    [InlineData(0)]
    [InlineData(-5)]
    public void Una_oferta_fuera_de_rango_se_rechaza(decimal monto) =>
        Assert.False(Abrir().Ofertar(D(monto), T0).Exito);

    [Fact]
    public void Nadie_ofrece_dos_veces_seguidas_ni_retrocede()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.Contains("No es tu turno", n.Ofertar(D(150m), T0).Error);
        n.Contraofertar(D(175m), T0);
        Assert.Contains("No se retrocede", n.Ofertar(D(130m), T0).Error);
        n.Ofertar(D(150m), T0);
        Assert.Contains("No se retrocede", n.Contraofertar(D(180m), T0).Error);
    }
}

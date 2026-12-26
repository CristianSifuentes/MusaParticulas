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

    [Fact] // El sistema valida contra el piso, sin revelarlo
    public void El_vendedor_no_puede_bajar_de_su_piso_y_el_piso_no_se_expone()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.False(n.Contraofertar(D(150m), T0).Exito);   // bajo el piso de 160
        Assert.False(n.Aceptar(Parte.Vendedor, T0).Exito);  // aceptar 140 tampoco
        Assert.DoesNotContain("160", n.Contraofertar(D(150m), T0).Error);
        // Reflexión: ningún miembro PÚBLICO de la clase se llama como el piso. Si alguien lo expone, esta prueba avisa.
        Assert.DoesNotContain(typeof(Negociacion).GetMembers(BindingFlags.Public | BindingFlags.Instance), m => m.Name.Contains("Piso"));
    }

    [Fact] // Tope de rondas: el sistema corta
    public void Al_llegar_al_tope_de_rondas_se_cierra_sin_acuerdo()
    {
        var n = Abrir(tope: 2);
        n.Ofertar(D(100m), T0); n.Contraofertar(D(185m), T0);
        n.Ofertar(D(110m), T0); n.Contraofertar(D(180m), T0);

        var tercera = n.Ofertar(D(120m), T0);

        Assert.Contains("tope de 2 rondas", tercera.Error);
        Assert.Equal(EstadoNegociacion.Cerrada, n.Estado);
        Assert.Null(n.Acuerdo);
    }

    [Fact]
    public void Una_negociacion_vence()
    {
        var n = Abrir();
        n.Ofertar(D(140m), T0);

        Assert.Contains("venció", n.Contraofertar(D(175m), T0.AddHours(49)).Error);
        Assert.Equal(EstadoNegociacion.Cerrada, n.Estado);
    }
}

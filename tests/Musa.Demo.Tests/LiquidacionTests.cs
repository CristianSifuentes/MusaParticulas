// tests/Musa.Demo.Tests/LiquidacionTests.cs · nada se paga sin firma, nunca dos veces, y nada se pierde en silencio.
using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 24. Mueve dinero de terceros, así que las invariantes son las del Plan FDE:
/// nada se paga sin una persona que firme, se paga en una vuelta posterior, nunca dos veces, y nada se pierde en silencio.
/// </summary>
public class LiquidacionTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly Vendedor Galeria = new(2, "Galería", 2, 0.20m);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2);
    private static readonly Variante Bloc = new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180);

    // params: se pueden pasar las variantes sueltas, separadas por comas.
    private static Pedido Despachado(int id, params Variante[] variantes)
    {
        var p = Pedido.EnLinea(id, 8, Fecha);
        foreach (var v in variantes) p.AgregarLinea(v, 1);
        p.Enviar();
        return p;
    }

    private static Liquidacion Propuesta(int id = 1) =>
        Liquidacion.Proponer(id, Galeria, [Despachado(901, Enmarcada, Bloc), Despachado(902, Enmarcada)]).Valor!;

    [Fact] // El sistema propone: solo la parte del vendedor, neto = subtotal − comisión, sin perder un centavo
    public void Proponer_toma_solo_lo_del_vendedor()
    {
        var l = Propuesta();

        Assert.Equal(2, l.Lineas.Count);
        Assert.All(l.Lineas, x => Assert.Equal(Dinero.EnBase(189.99m), x.Subtotal));
        Assert.Equal(Dinero.EnBase(2 * (189.99m - 38.00m)), l.Total);
        Assert.Equal(EstadoLiquidacion.Propuesta, l.Estado);
    }

    [Fact]
    public void No_se_liquida_lo_que_no_se_despacho()
    {
        var sinEnviar = Pedido.EnLinea(903, 8, Fecha);
        sinEnviar.AgregarLinea(Enmarcada, 1);

        Assert.Contains("despachó", Liquidacion.Proponer(1, Galeria, [sinEnviar]).Error);
    }

    [Theory] // El humano firma
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("sistema")]
    [InlineData("Sistema")]
    public void Solo_una_persona_con_nombre_aprueba(string persona) =>
        Assert.False(Propuesta().Aprobar(persona).Exito);

    [Fact]
    public void Nunca_se_paga_algo_que_nadie_firmo() =>
        Assert.False(Propuesta().MarcarPagada("TRX-0001").Exito);
}

// tests/Musa.Demo.Tests/PiezaNegociadaTests.cs · primero lo que hoy pasa al negociar una pieza única; después, apartar antes de aceptar.
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 31 · negociar una pieza ÚNICA. Primero la CARACTERIZACIÓN: hoy la negociación no sabe si la obra sigue
/// disponible, y el pedido rechaza un acuerdo sobre algo que se vende por ejemplar. Se escribieron antes del cambio.
/// </summary>
public class PiezaNegociadaTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    // PorEjemplar: true → una obra que se vende por ejemplar concreto (escena 18), no por cantidad.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);

    // Una negociación lista para aceptar: 300 → 360 → 345, con piso 330.
    private static Negociacion Negociar()
    {
        var n = Negociacion.Abrir(31, 8, Acuarela, Dinero.EnBase(330m), T0, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(300m), T0);
        n.Contraofertar(Dinero.EnBase(360m), T0.AddMinutes(5));
        n.Ofertar(Dinero.EnBase(345m), T0.AddMinutes(9));
        return n;
    }

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact] // La célula negocia sin saber si la obra sigue libre: eso no es asunto suyo
    public void Una_pieza_unica_se_negocia_y_se_acepta_como_cualquier_otra()
    {
        var acuerdo = Negociar().Aceptar(Parte.Vendedor, T0.AddMinutes(10));

        Assert.True(acuerdo.Exito);
        Assert.Equal(Dinero.EnBase(345m), acuerdo.Valor!.Precio);
    }
}

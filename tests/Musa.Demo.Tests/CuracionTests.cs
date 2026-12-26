// tests/Musa.Demo.Tests/CuracionTests.cs · lo que se recomienda: calculado, desechable y de solo lectura.
using Musa.Demo.Aplicacion;
using Musa.Demo.Curacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 22. Sin caracterización nueva: el módulo es nuevo, solo se suscribe al bus
/// y no escribe en consola, así que las salidas y las 98 pruebas anteriores no cambian.
/// </summary>
public class CuracionTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Mas_vendidos_suma_unidades_por_producto()
    {
        var t = new Tendencias();
        await t.AlEnviarseUnPedido(new PedidoEnviado(1, 8, [(22, 3), (36, 1)]), default);
        await t.AlEnviarseUnPedido(new PedidoEnviado(2, 6, [(22, 2), (2, 1)]), default);

        // Una expresión de colección como valor esperado: el orden importa, empates incluidos (#2 antes que #36).
        Assert.Equal([(22, 5), (2, 1), (36, 1)], t.MasVendidos(3));
    }
}

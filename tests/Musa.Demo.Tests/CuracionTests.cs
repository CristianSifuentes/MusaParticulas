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

    [Fact] // Con el bus y su bandeja de entrada, un envío duplicado no infla el ranking
    public async Task Un_envio_duplicado_no_infla_el_ranking()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var t = new Tendencias();
        bus.Suscribir<PedidoEnviado>("Curación", t.AlEnviarseUnPedido);
        var envio = new PedidoEnviado(1, 8, [(22, 3)]);

        var original = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            await bus.PublicarAsync(envio);
            await bus.PublicarAsync(envio);
            await bus.EsperarInactivoAsync();
        }
        finally { Console.SetOut(original); }

        Assert.Equal([(22, 3)], t.MasVendidos(1));
    }
}

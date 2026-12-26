// tests/Musa.Demo.Tests/FilaPorReceptorTests.cs · primero el orden que no puede cambiar; después, el que reintenta se atrasa solo.

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 37 · un receptor que espera su reintento no debe detener a los demás. Primero la CARACTERIZACIÓN de lo que no
/// puede cambiar: cada receptor recibe las hormonas en el orden en que se publicaron, aunque sean de tipos distintos.
/// </summary>
[Collection(nameof(ConsolaCompartida))]
public class FilaPorReceptorTests
{
    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cada_receptor_recibe_en_el_orden_de_publicacion()
    {
        var bus = new BusEnMemoria(new BandejaDeEntrada());
        var a = new List<int>();
        var b = new List<int>();
        // A escucha DOS tipos: su orden tiene que ser el de publicación, mezclando los dos (PedidoEnviado en negativo).
        bus.Suscribir<PedidoCreado>("A", (e, _) => { a.Add(e.PedidoId); return Task.CompletedTask; });
        bus.Suscribir<PedidoEnviado>("A", (e, _) => { a.Add(-e.PedidoId); return Task.CompletedTask; });
        bus.Suscribir<PedidoCreado>("B", (e, _) => { b.Add(e.PedidoId); return Task.CompletedTask; });

        for (var i = 1; i <= 50; i++)
        {
            await bus.PublicarAsync(new PedidoCreado(i, 6, i));
            await bus.PublicarAsync(new PedidoEnviado(i, 6, [(1, 1)]));
        }
        await bus.EsperarInactivoAsync();

        Assert.Equal(Enumerable.Range(1, 50).SelectMany(i => new[] { i, -i }), a);
        Assert.Equal(Enumerable.Range(1, 50), b);
    }
}

// tests/Musa.Demo.Tests/FallasPermanentesTests.cs · primero lo que pasa hoy con una falla que nunca se va a arreglar.
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 34 · R19, lo que se sabe permanente no se reintenta. Primero la CARACTERIZACIÓN: con la política de la escena 28,
/// un PedidoCreado de un cliente inexistente se intenta 3 veces antes de morir. Se escribieron antes del cambio.
/// </summary>
[Collection(nameof(ConsolaCompartida))] // el bus escribe en consola: las pruebas que la silencian no corren a la vez
public class FallasPermanentesTests
{

    private static Notificaciones Notificaciones() =>
        new(new CatalogoEnMemoria(TimeSpan.Zero), [new NotificadorEmail(new EmailEnConsola())]);

    // ── Caracterización ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Un_cliente_inexistente_hace_fallar_a_Notificaciones()
    {
        var falla = await Record.ExceptionAsync(() => Notificaciones().AlCrearseUnPedido(new PedidoCreado(901, 999, 10m), default));

        Assert.NotNull(falla);
    }
}

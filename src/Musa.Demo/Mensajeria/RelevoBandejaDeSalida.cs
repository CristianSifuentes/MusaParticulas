// Mensajeria/RelevoBandejaDeSalida.cs · la bandeja de salida se vacía sola, cada tanto, sin esperar a que se cree un pedido.
namespace Musa.Demo.Mensajeria;

/// <summary>
/// Escena 32 · el relevo de la bandeja de salida como un proceso que da vueltas. El caso de uso ya intenta publicar
/// enseguida (escena 27); esto es la red de seguridad: cada «intervalo» despacha lo que quedó pendiente (el broker estaba
/// caído, el proceso se reinició). No depende de Microsoft.Extensions.Hosting: un BackgroundService lo envuelve en una
/// línea donde haya un host (Musa.Notificaciones), y el demo lo corre como una tarea más.
/// </summary>
public sealed class RelevoBandejaDeSalida(BandejaDeSalida bandeja, IBusDeEventos bus, TimeSpan intervalo, TimeProvider? reloj = null)
{
    public int Vueltas { get; private set; }

    public async Task CorrerAsync(CancellationToken ct)
    {
        // PeriodicTimer: un tic cada «intervalo», sin solaparse (la vuelta siguiente espera a que termine la anterior).
        // TimeProvider: en las pruebas se puede cambiar el reloj; en producción es el del sistema.
        using var timer = new PeriodicTimer(intervalo, reloj ?? TimeProvider.System);
        // ✗ while: la primera vuelta llega después del primer tic. Lo pendiente al arrancar espera un intervalo entero.
        while (await timer.WaitForNextTickAsync(ct))
        {
            Vueltas++;
            await bandeja.DespacharAsync(bus, ct);
        }
    }
}

// Salida/PasarelaPagosSimulada.cs · una pasarela de mentira con las dos fallas que importan.
using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;

namespace Musa.Demo.Salida;

/// <summary>
/// Una pasarela de pagos de mentira, con las dos fallas que importan:
///   - FallarProximas: no transfiere y responde error (caída).
///   - CobrarSinResponder: TRANSFIERE y luego se corta la respuesta. Es la trampa clásica: quien reintenta sin clave
///     de idempotencia paga dos veces. Con la clave, la pasarela reconoce la orden y devuelve la misma referencia.
/// Las pasarelas reales ofrecen lo mismo (una clave de idempotencia por petición); el nombre exacto depende del proveedor.
/// </summary>
public sealed class PasarelaPagosSimulada : IPasarelaPagos
{
    private readonly ConcurrentDictionary<string, string> _porClave = new();
    private int _siguiente;

    public int Transferencias => _porClave.Count; // una transferencia por clave, nunca más
    public int FallarProximas { get; set; }
    public bool CobrarSinResponder { get; set; }

    public Task<Resultado<string>> TransferirAsync(OrdenDePago orden, CancellationToken ct = default)
    {
        if (FallarProximas > 0)
        {
            FallarProximas--;
            return Task.FromResult(Resultado<string>.Falla("la pasarela no está disponible"));
        }
        // GetOrAdd: si la clave ya pasó por aquí, devuelve la MISMA referencia sin transferir otra vez.
        // Interlocked.Increment: un contador seguro entre hilos. :D4 → 4 dígitos con ceros a la izquierda.
        var referencia = _porClave.GetOrAdd(orden.ClaveIdempotencia, _ => $"TRX-{Interlocked.Increment(ref _siguiente):D4}");
        if (CobrarSinResponder)
        {
            CobrarSinResponder = false;
            return Task.FromResult(Resultado<string>.Falla("tiempo de espera agotado (¿se transfirió o no?)"));
        }
        return Task.FromResult(Resultado<string>.Ok(referencia));
    }
}

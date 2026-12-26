// Liquidaciones/Liquidacion.cs · el segundo módulo con carpeta propia: pagarle a un tercero, con todas las reglas juntas.
using Musa.Demo.Dominio;

namespace Musa.Demo.Liquidaciones;

// Escena 24 · liquidar es pagarle a un vendedor lo que vendió, menos la comisión. Mueve dinero de TERCEROS, así que aquí
// se juntan todas las reglas que veníamos escribiendo: el sistema propone, una persona firma, el pago se ejecuta en una
// vuelta posterior (bandeja de salida, DC23), con clave de idempotencia ante la pasarela, y lo que falla demasiadas veces
// va a mensajes muertos (R19) para que lo vea una persona. Nada se corrige con UPDATE: se agregan asientos.

public enum EstadoLiquidacion { Propuesta, Aprobada, Pagada, Rechazada }

/// <summary>Una línea por sub-pedido del vendedor. Neto = lo que se le paga.</summary>
public sealed record LineaLiquidacion(int PedidoId, Dinero Subtotal, Dinero Comision)
{
    // Dinero - Dinero: el operador de la escena 16, que se niega a restar monedas distintas.
    public Dinero Neto => Subtotal - Comision;
}

/// <summary>Lo que se le manda a la pasarela. La clave es estable: reintentar con ella nunca paga dos veces.</summary>
public sealed record OrdenDePago(string ClaveIdempotencia, int LiquidacionId, int VendedorId, Dinero Monto);

/// <summary>Puerto hacia la pasarela de pagos (un ente externo, escena 15). En producción: el API de transferencias del proveedor.</summary>
// Resultado<string>: la referencia de la transferencia, o por qué no se pudo. Una caída es una respuesta, no una excepción.
public interface IPasarelaPagos
{
    Task<Resultado<string>> TransferirAsync(OrdenDePago orden, CancellationToken ct = default);
}
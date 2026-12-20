// Dominio/Envio.cs · cuánto cuesta enviar una obra, armado con piezas pequeñas.
namespace Musa.Demo.Dominio;

// Composición sobre herencia.
// ✗ Herencia: EnvioPintura → EnvioPinturaFragil → EnvioPinturaFragilInternacionalConSeguro… (explosión de clases)
// ✓ Composición: el cotizador TIENE una lista de cargos pequeños, y cada uno decide si aplica.

// Todo lo que un cargo necesita para decidir, en un solo paquete.
public sealed record ContextoEnvio(Producto Producto, Pais PaisSucursal, Pais PaisCliente);

// Cada cargo responde dos preguntas: ¿aplico a este envío? y ¿cuánto cobro?
public interface ICargoEnvio
{
    string Nombre { get; }
    bool Aplica(ContextoEnvio c);
    decimal Calcular(ContextoEnvio c);
}

public sealed class EnvioBase : ICargoEnvio
{
    public string Nombre => "Envío base";
    public bool Aplica(ContextoEnvio c) => true; // siempre
    public decimal Calcular(ContextoEnvio c) => 15m;
}

// El cotizador TIENE cargos (composición) y no sabe cuáles ni cuántos.
public sealed class CotizadorEnvio(IEnumerable<ICargoEnvio> cargos)
{
    // LINQ: Where filtra los que aplican, Select arma (nombre, monto) y ToList los materializa.
    public IReadOnlyList<(string Cargo, decimal Monto)> Cotizar(ContextoEnvio contexto) =>
        cargos.Where(c => c.Aplica(contexto))
              .Select(c => (c.Nombre, c.Calcular(contexto)))
              .ToList();
}

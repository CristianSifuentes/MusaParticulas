// Salida/ProveedorSimulado.cs · un ente externo de mentira y las respuestas grabadas: todo sin red.

namespace Musa.Demo.Salida;

/// <summary>Lee las respuestas grabadas incrustadas en el ensamblado (Salida/Contratos/*.json).</summary>
public static class ContratosGrabados
{
    public const string RestCountriesDeprecada = "restcountries-v3.1-deprecada.json";
    public const string RestCountriesFormatoHistorico = "restcountries-v3.1-formato-historico.json";

    // El .csproj los incrusta con el nombre lógico «Contratos.<archivo>»: se leen del ensamblado, no del disco.
    public static string Leer(string archivo)
    {
        using var flujo = typeof(ContratosGrabados).Assembly.GetManifestResourceStream($"Contratos.{archivo}")
                          ?? throw new InvalidOperationException($"No existe el contrato grabado {archivo}.");
        using var lector = new StreamReader(flujo);
        return lector.ReadToEnd();
    }
}

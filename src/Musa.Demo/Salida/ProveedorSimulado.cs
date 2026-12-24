// Salida/ProveedorSimulado.cs · un ente externo de mentira y las respuestas grabadas: todo sin red.
using System.Net;  // HttpStatusCode
using System.Text; // Encoding

namespace Musa.Demo.Salida;

/// <summary>
/// Un ente externo de mentira para la escena 15 y las pruebas: responde con un contrato grabado o falla a propósito.
/// Se enchufa DEBAJO del HttpClient, así el adaptador real corre su código completo sin tocar la red.
/// </summary>
// HttpMessageHandler: la pieza que de verdad manda la petición. HttpClient le delega SendAsync; aquí no sale nada a la red.
public sealed class ProveedorSimulado(Func<CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
{
    public int Llamadas { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Llamadas++;
        return responder(ct);
    }

    public static ProveedorSimulado Grabado(string contrato) => Responde(HttpStatusCode.OK, ContratosGrabados.Leer(contrato));

    public static ProveedorSimulado Responde(HttpStatusCode estado, string cuerpo) =>
        new(_ => Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") }));

    // Lo que hace un servidor caído: la conexión se rechaza y HttpClient lanza HttpRequestException.
    public static ProveedorSimulado Caido() =>
        new(_ => throw new HttpRequestException("Connection refused"));

    // Lo que hace un servidor lento: tarda más que el tiempo de espera del HttpClient, que cancela la petición.
    public static ProveedorSimulado Lento(TimeSpan demora) =>
        new(async ct => { await Task.Delay(demora, ct); return new HttpResponseMessage(HttpStatusCode.OK); });

    // new(this): un HttpClient que usa ESTE manejador en vez de la red. Timeout: el límite de espera del cliente.
    public HttpClient Cliente(TimeSpan? limite = null) =>
        new(this) { BaseAddress = new Uri("https://restcountries.com/"), Timeout = limite ?? TimeSpan.FromSeconds(5) };
}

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

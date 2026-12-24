// Escenas/E15_EnteExterno.cs · escena 15: hablar con quien no controlamos.

namespace Musa.Demo.Escenas;

public sealed class E15_EnteExterno : IEscena
{
    public int Numero => 15;
    public string Titulo => "Llega un ente externo: hablar con quien no controlamos";
    public string Idea => "El proveedor entra por un puerto en NUESTRO idioma y un adaptador que traduce; su caída o su cambio son un Resultado, no una explosión.";
    public string Analogia => "Digestión: no pones la proteína de la vaca en tu músculo; la descompones en aminoácidos y fabricas la tuya. La membrana solo deja pasar lo traducido.";
    public (string, string) Entrevista => (
        "¿Cómo integras una API externa que no controlas?",
        "Puerto en mi idioma; adaptador anticorrupción cuyo DTO no sale de ahí; resiliencia en el borde (IHttpClientFactory: tiempo de espera, "
        + "reintentos solo en lecturas, circuit breaker; idempotencia en escrituras); caché o foto para lo que se usa en una venta; "
        + "pruebas con respuestas GRABADAS. Y antes, tamaño justo: a veces lo mejor es importar los datos y no llamar en tiempo de ejecución.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Lo que pasó el 2026-12-19 al preparar esta escena (R12 ocurrió de verdad)");
        Ui.Info("GET https://restcountries.com/v3.1/alpha/cl → 301 → files-03.restcountries.com/countries.00/legacy.json");
        Ui.Info("v1–v4 retiradas · la v5 exige cuenta y API key (Bearer) · plan gratuito: 1.000 peticiones al mes");
        Ui.Nota("Un cliente escrito contra la v3.1 dejó de funcionar sin un solo cambio nuestro. Por eso existe la capa anticorrupción.");
        await Task.CompletedTask;
    }
}

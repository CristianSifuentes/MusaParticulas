// Escenas/E12_RequerimientoNuevo.cs · escena 12: así entra un requerimiento real, del glosario al diff.
using Musa.Demo.Datos;       // ILectorCatalogo, ILectorGeografia
using Musa.Demo.Dominio;     // Subdivision, Pedido

namespace Musa.Demo.Escenas;

public sealed class E12_RequerimientoNuevo(ILectorGeografia geografia, ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 12;
    public string Titulo => "Llega un requerimiento nuevo: ventas por \"estado\" en Chile y Ecuador";
    public string Idea => "Un buen diseño no evita cambiar código: hace que el cambio sea pequeño, predecible y sin reescribir reglas.";
    public string Analogia => "La célula se adapta sin mutar su ADN: expresa una proteína nueva (el dato) y otra célula gana un receptor (Analítica).";
    public (string, string) Entrevista => (
        "¿Cómo sabes si tu arquitectura aguanta un cambio de requerimiento?",
        "Por la forma del diff: si el cambio AGREGA piezas y solo ajusta por dónde viaja el dato nuevo, el diseño funciona. "
        + "Si obliga a reescribir reglas o a tocar módulos ajenos, hay acoplamiento. Y antes del código: glosario y definición del negocio.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var subdivisiones = await geografia.SubdivisionesAsync(ct);
        var paises = (await catalogo.PaisesAsync(ct)).ToDictionary(p => p.PaisId);
        var clientes = (await catalogo.ClientesAsync(ct)).ToDictionary(c => c.ClienteId);

        // Estación de Descubrimiento: primero el lenguaje del cliente, después el código.
        Ui.Paso("Descubrimiento · glosario: el cliente dijo \"estado\"");
        foreach (var grupo in subdivisiones.GroupBy(s => s.PaisId))
            Ui.Info($"{paises[grupo.Key].NombrePais,-8} → {grupo.First().Tipo}: {string.Join(", ", grupo.Select(s => $"{s.Nombre} ({s.CodigoIso})"))}");
        Ui.Nota("Ni Chile ni Ecuador tienen estados. En el código: Subdivision (ISO 3166-2).");
        Ui.Nota("\"Solo Ecuador y Chile\" es DATO, no un if: un país sin subdivisiones cargadas se reporta por país.");
    }
}

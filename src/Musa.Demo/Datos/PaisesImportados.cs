// Datos/PaisesImportados.cs · el escalón 0: los países se importan, no se consultan en cada operación.
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

/// <summary>
/// DC17 · tamaño justo: los países casi no cambian, así que se IMPORTAN y no se consultan a un tercero en cada operación.
/// Fuente: la tabla Paises de Musa + las monedas oficiales (ISO 4217), cargadas como datos. Cero llamadas externas.
/// </summary>
public sealed class PaisesImportados(ILectorCatalogo catalogo) : IFuentePaises
{
    public string Nombre => "datos importados de Musa";

    // Un país puede tener más de una moneda oficial (Panamá: balboa y dólar).
    private static readonly Dictionary<string, string[]> Monedas = new()
    {
        ["AR"] = ["ARS"], ["CL"] = ["CLP"], ["PE"] = ["PEN"], ["CO"] = ["COP"], ["MX"] = ["MXN"], ["BR"] = ["BRL"],
        ["UY"] = ["UYU"], ["PY"] = ["PYG"], ["BO"] = ["BOB"], ["EC"] = ["USD"], ["PA"] = ["PAB", "USD"],
        // VE queda sin cargar a propósito: el código vigente (VES o VED) está por confirmar. Mejor vacío que inventado.
    };

    public async Task<Resultado<DatosPais>> ObtenerAsync(string codigoPais, CancellationToken ct = default)
    {
        var pais = (await catalogo.PaisesAsync(ct))
            .FirstOrDefault(p => p.CodigoPais.Equals(codigoPais, StringComparison.OrdinalIgnoreCase));
        if (pais is null) return Resultado<DatosPais>.Falla($"El país «{codigoPais}» no está en Musa.");

        // GetValueOrDefault(…, []): si no hay monedas cargadas, una lista vacía (nunca null).
        return Resultado<DatosPais>.Ok(new DatosPais(pais.CodigoPais, pais.NombrePais, pais.Continente,
            Monedas.GetValueOrDefault(pais.CodigoPais, []), Nombre));
    }
}

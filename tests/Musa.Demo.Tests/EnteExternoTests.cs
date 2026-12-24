// tests/Musa.Demo.Tests/EnteExternoTests.cs · el contrato del proveedor, su caída y su cambio, sin tocar la red.
using System.Net;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 15 (DC15–DC17): el contrato del proveedor, su caída y su cambio.
/// Ninguna prueba toca la red: el adaptador REAL corre sobre ProveedorSimulado y contratos grabados.
/// </summary>
public class EnteExternoTests
{
    private static PaisesRestCountries Adaptador(ProveedorSimulado p, TimeSpan? limite = null) => new(p.Cliente(limite));

    [Fact] // R12: la respuesta REAL grabada el 2026-12-19 cuando la v3.1 fue retirada
    public async Task El_contrato_grabado_de_la_deprecacion_es_una_falla_clara()
    {
        var r = await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesDeprecada)).ObtenerAsync("CL");

        Assert.False(r.Exito);
        Assert.Contains("countries.version_deprecated", r.Error);
    }

    [Fact] // Capa anticorrupción: su idioma entra, el nuestro sale
    public async Task El_formato_v31_se_traduce_a_nuestro_idioma()
    {
        var r = await Adaptador(ProveedorSimulado.Grabado(ContratosGrabados.RestCountriesFormatoHistorico)).ObtenerAsync("CL");

        Assert.True(r.Exito, r.Error);
        // Igualdad de records: compara campo por campo. Las monedas (una lista) se comparan aparte.
        Assert.Equal(new DatosPais("CL", "Chile", "América del Sur", r.Valor!.Monedas, "REST Countries v3.1"), r.Valor);
        Assert.Equal(["CLP"], r.Valor.Monedas);
    }

    [Fact] // El glosario no se inventa: lo que no sabemos traducir es una falla con su motivo
    public async Task Una_subregion_sin_traduccion_no_se_inventa()
    {
        var json = ContratosGrabados.Leer(ContratosGrabados.RestCountriesFormatoHistorico).Replace("South America", "Polynesia");

        var r = await Adaptador(ProveedorSimulado.Responde(HttpStatusCode.OK, json)).ObtenerAsync("CL");

        Assert.False(r.Exito);
        Assert.Contains("Polynesia", r.Error);
    }

    [Fact] // Lector tolerante: campos nuevos del proveedor no rompen nada
    public async Task Un_campo_nuevo_del_proveedor_se_ignora()
    {
        var json = ContratosGrabados.Leer(ContratosGrabados.RestCountriesFormatoHistorico)
            .Replace("\"cca2\": \"CL\",", "\"cca2\": \"CL\", \"campoQueNoExistiaAyer\": {\"x\": 1},");

        Assert.True((await Adaptador(ProveedorSimulado.Responde(HttpStatusCode.OK, json)).ObtenerAsync("CL")).Exito);
    }
}

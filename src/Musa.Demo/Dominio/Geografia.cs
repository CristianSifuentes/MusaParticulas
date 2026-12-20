// Dominio/Geografia.cs · el vocabulario nuevo que trajo el requerimiento «ventas por estado».
namespace Musa.Demo.Dominio;

// Glosario (Descubrimiento): el cliente dice "estado", pero ni Chile ni Ecuador tienen estados.
// Chile → Región · Ecuador → Provincia. En el código se llama Subdivision (ISO 3166-2).

/// <summary>Nivel de país inmediatamente inferior: región en Chile, provincia en Ecuador.</summary>
public sealed record Subdivision(int SubdivisionId, int PaisId, string CodigoIso, string Nombre, string Tipo);

// Datos/GeografiaEnMemoria.cs · un puerto nuevo y su adaptador en memoria: dónde queda cada ciudad.
using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// Segregación de interfaces: la geografía es un contrato aparte; no engordamos ILectorCatalogo
/// ni obligamos a quien solo lee productos a conocer subdivisiones.
/// </summary>
public interface ILectorGeografia
{
    Task<IReadOnlyList<Subdivision>> SubdivisionesAsync(CancellationToken ct = default);
}

/// <summary>
/// v1 en memoria: la base Musa todavía no tiene tabla Subdivisiones y el demo no escribe en ella.
/// En producción serían dos tablas: Subdivisiones y MapeoCiudades (PaisID, Ciudad → SubdivisionID).
/// </summary>
public sealed class GeografiaEnMemoria : ILectorGeografia
{
    // "Solo Chile y Ecuador" vive AQUÍ, como filas: Perú se sumaría agregando filas, sin tocar código.
    private static readonly Subdivision[] Subdivisiones =
    [
        new(1, 2, "CL-RM", "Metropolitana de Santiago", "Región"),
        new(2, 2, "CL-VS", "Valparaíso", "Región"),
        new(3, 2, "CL-BI", "Biobío", "Región"),
        new(4, 2, "CL-AN", "Antofagasta", "Región"),
        new(5, 10, "EC-P", "Pichincha", "Provincia"),
        new(6, 10, "EC-G", "Guayas", "Provincia"),
        new(7, 10, "EC-M", "Manabí", "Provincia"),
    ];

    // Task.FromResult<T>: una tarea ya terminada; en memoria no hay nada que esperar.
    public Task<IReadOnlyList<Subdivision>> SubdivisionesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Subdivision>>(Subdivisiones);
}

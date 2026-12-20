// Datos/CatalogoEnMemoria.cs · un ADAPTADOR del puerto ILectorCatalogo: lee arreglos en memoria.
using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// Catálogo con filas REALES copiadas de la base Musa (IDs, nombres y precios).
/// Simula la latencia de una base remota para que lo asíncrono se note.
/// </summary>
// ": ILectorCatalogo" = esta clase PROMETE cumplir el puerto. Si le falta un miembro, no compila.
// (TimeSpan latencia): constructor primario; latencia vive en toda la clase.
public sealed class CatalogoEnMemoria(TimeSpan latencia) : ILectorCatalogo
{
    // Encadenar constructores: ": this(…)" llama al primario. Quien no elige latencia recibe 150 ms.
    public CatalogoEnMemoria() : this(TimeSpan.FromMilliseconds(150)) { }

    // Interpolación con formato: {valor:0} = sin decimales.
    public string Origen => $"memoria (filas reales de Musa, latencia simulada {latencia.TotalMilliseconds:0} ms)";

    // static readonly: UN arreglo para todas las instancias, que nadie puede reemplazar.
    // [ … ] es una expresión de colección (C# 12); new(…) sin tipo: el tipo lo dice la declaración (Pais[]).
    private static readonly Pais[] Paises =
    [
        new(1, "AR", "Argentina", "América del Sur"),
        new(2, "CL", "Chile", "América del Sur"),
    ];

    // SucursalId, nombre, ciudad y PaisId: la relación con Pais va por id, como la clave foránea.
    private static readonly Sucursal[] Sucursales =
    [
        new(1, "Sucursal Buenos Aires Centro", "Buenos Aires", 1),
        new(2, "Sucursal Palermo", "Buenos Aires", 1),
        new(3, "Sucursal Córdoba", "Córdoba", 1),
        new(4, "Sucursal Santiago Centro", "Santiago", 2),
        new(5, "Sucursal Providencia", "Santiago", 2),
    ];

    private static readonly Empleado[] Empleados =
    [
        new(1, "Carlos", "García", 1, "Gerente de Sucursal"),
        new(2, "María", "López", 2, "Jefe de Ventas"),
        new(3, "Juan", "Martínez", 3, "Vendedor Senior"),
        new(4, "Ana", "Rodríguez", 4, "Vendedor Junior"),
        new(5, "Luis", "González", 5, "Cajero"),
    ];

    // Varios elementos por línea: la colección no exige uno por renglón.
    private static readonly TipoCliente[] Tipos =
    [
        new(1, "Regular"), new(2, "Premium"), new(3, "Corporativo"), new(4, "VIP"),
    ];

    // Cinco clientes reales, uno de cada tipo (y dos Regulares): id, nombre, apellido, PaisId, TipoClienteId.
    private static readonly Cliente[] Clientes =
    [
        new(2, "Florencia", "López", 2, 3),
        new(6, "Agustina", "Hernández", 2, 2),
        new(8, "Luciana", "Sánchez", 2, 1),
        new(16, "Jimena", "Ramos", 1, 1),
        new(94, "Valentina", "Castro", 1, 4),
    ];

    private static readonly Categoria[] Categorias =
    [
        new(1, "Pintura"), new(2, "Escultura"), new(3, "Fotografía"), new(4, "Materiales de Arte"),
        new(5, "Cerámica"), new(6, "Libros de Arte"), new(7, "Grabado y Serigrafía"), new(8, "Ilustración y Láminas"),
    ];

    // Un método de una línea con => (cuerpo de expresión). Todos los catálogos se leen igual: con Leer.
    public Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default) => Leer(Paises, ct);
    public Task<IReadOnlyList<Sucursal>> SucursalesAsync(CancellationToken ct = default) => Leer(Sucursales, ct);
    public Task<IReadOnlyList<Empleado>> EmpleadosAsync(CancellationToken ct = default) => Leer(Empleados, ct);
    public Task<IReadOnlyList<TipoCliente>> TiposClienteAsync(CancellationToken ct = default) => Leer(Tipos, ct);
    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) => Leer(Clientes, ct);
    public Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct = default) => Leer(Categorias, ct);

    // Espera de E/S simulada: no ocupa ningún hilo mientras "viaja" la consulta.
    // <T>: un método genérico sirve para los 7 catálogos. async: puede esperar con await.
    private async Task<IReadOnlyList<T>> Leer<T>(T[] filas, CancellationToken ct)
    {
        await Task.Delay(latencia, ct); // si cancelan el token, Delay lanza y la lectura se aborta
        return filas; // un T[] ya es un IReadOnlyList<T>: sale como vista de solo lectura
    }
}

// Puertos/Puertos.cs · los PUERTOS: lo que el núcleo le pide al mundo de afuera, sin saber quién le responde.
// Un puerto es una interfaz. Un ADAPTADOR es una clase que la cumple: en memoria, SQL Server, mañana una API.
using Musa.Demo.Mensajeria; // escena 27: BandejaDeSalida
using Musa.Demo.Dominio; // los puertos hablan en el idioma del dominio: Pais, Producto, Pedido…

namespace Musa.Demo.Puertos;

// Escena 38 · cierra R2. Los PUERTOS viven aquí, del lado de quien los usa (Aplicación, Mensajería, Curación, Liquidaciones),
// y Datos/ solo los implementa (memoria o SQL Server). Antes vivían en Datos/, junto a sus implementaciones: para pedir
// «dame los clientes» había que mirar la carpeta de quien los guarda.

// Segregación de interfaces: quien solo LEE el catálogo (reportes, cotizador) no ve
// métodos para guardar pedidos, y quien guarda pedidos no carga con el catálogo.
// ✗ Interfaz gorda: IMusaTodo { ProductosAsync(); GuardarPedido(); BorrarCliente(); ... }

/// <summary>Lectura de los 7 catálogos/maestros. Implementaciones: memoria o SQL Server.</summary>
public interface ILectorCatalogo
{
    // Una propiedad también es parte del contrato: cada adaptador dice de dónde lee.
    string Origen { get; }
    // Task<…>: la respuesta llega DESPUÉS (es E/S: red, disco). IReadOnlyList: quien la recibe solo lee.
    // CancellationToken ct = default: opcional; quien no tiene token, no lo pasa (y no se cancela nunca).
    Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Sucursal>> SucursalesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Empleado>> EmpleadosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TipoCliente>> TiposClienteAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Categoria>> CategoriasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default);
}

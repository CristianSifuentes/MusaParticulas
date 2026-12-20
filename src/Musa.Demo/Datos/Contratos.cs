// Datos/Contratos.cs · los PUERTOS: lo que Musa le pide al mundo de afuera, sin saber quién le responde.
// Un puerto es una interfaz. Un ADAPTADOR es una clase que la cumple: en memoria, SQL Server, mañana una API.
using Musa.Demo.Dominio; // los puertos hablan en el idioma del dominio: Pais, Producto, Pedido…

namespace Musa.Demo.Datos;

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

// El otro puerto, separado del de lectura. Pedidos + DetallePedidos: la única "escritura" del demo.
/// <summary>Pedidos + DetallePedidos. Siempre en memoria: el demo nunca escribe en la base Musa.</summary>
public interface IRepositorioPedidos
{
    // Síncrono a propósito: pedir un número no es E/S en ninguna implementación de hoy.
    int SiguienteId();
    // Guardar SÍ es asíncrono: el día que sea una base, habrá que esperar a la red.
    Task GuardarAsync(Pedido pedido, CancellationToken ct = default);
    // Pedido? : puede no existir. Quien llama está obligado (por Nullable) a revisar el null.
    Pedido? Obtener(int pedidoId);
    IReadOnlyList<Pedido> Todos();
}

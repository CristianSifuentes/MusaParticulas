// Dominio/Catalogos.cs · las tablas maestras de Musa como records.
namespace Musa.Demo.Dominio;

// Las 9 tablas de Musa. Siete son catálogos/maestros inmutables (records);
// Pedidos + DetallePedidos forman la célula viva (ver Pedido.cs).
//
// record posicional: UNA línea declara el constructor, propiedades de solo inicio (init),
// igualdad por valor, ToString legible y copias con "with". sealed: nadie hereda de él.

public sealed record Pais(int PaisId, string CodigoPais, string NombrePais, string Continente);

// PaisId: la relación con Pais va por id, igual que la clave foránea en la tabla.
public sealed record Sucursal(int SucursalId, string NombreSucursal, string Ciudad, int PaisId);

public sealed record Empleado(int EmpleadoId, string Nombre, string Apellido, int SucursalId, string Cargo);

// 1 Regular, 2 Premium, 3 Corporativo, 4 VIP: el tipo decide el descuento (ver Descuentos.cs).
public sealed record TipoCliente(int TipoClienteId, string NombreTipo);

// Un record también puede tener cuerpo: aquí, una propiedad calculada a partir de las posicionales.
// Ciudad llegó con la escena 12: opcional y AL FINAL, así cada new Cliente(…) de siempre sigue compilando.
public sealed record Cliente(int ClienteId, string Nombre, string Apellido, int PaisId, int TipoClienteId,
                            string? Ciudad = null)
{
    public string NombreCompleto => $"{Nombre} {Apellido}";
}

public sealed record Categoria(int CategoriaId, string NombreCategoria);

// decimal para dinero, int para stock. Una declaración larga se puede partir después de una coma.
public sealed record Producto(int ProductoId, string CodigoProducto, string NombreProducto,
                             int CategoriaId, decimal Precio, int Stock);

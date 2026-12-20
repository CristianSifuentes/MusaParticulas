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

// Dominio/Pedido.cs · la célula viva de Musa: un pedido y sus líneas (tablas Pedidos + DetallePedidos).
namespace Musa.Demo.Dominio;

// enum: un conjunto cerrado de valores con nombre. Un pedido está en uno, y solo uno, de estos estados.
public enum EstadoPedido { EnProceso, Enviado, Completado, Cancelado }

// Subtotal es una propiedad calculada dentro del record: cantidad × precio, siempre al día.
/// <summary>Una fila de DetallePedidos. Guarda el PrecioUnitario del momento (no el Precio actual).</summary>
public sealed record DetallePedido(int ProductoId, string NombreProducto, int Cantidad, decimal PrecioUnitario)
{
    public decimal Subtotal => Cantidad * PrecioUnitario;
}

// Constructor primario (C# 12): los parámetros entre paréntesis existen en toda la clase.
// sealed: nadie hereda de Pedido, así la membrana no se puede saltar con una subclase.
/// <summary>
/// La célula de Musa (Alan Kay). El estado vive detrás de la membrana:
/// nadie escribe Estado, Descuento ni las líneas directamente; solo se envían mensajes
/// (AgregarLinea, AplicarDescuento, Enviar, Completar, Cancelar) y la célula decide.
/// </summary>
public sealed class Pedido(int pedidoId, int clienteId, int sucursalId, int empleadoId, DateTime fechaPedido)
{
    // Identidad: se fija al nacer y no cambia nunca ({ get; } sin set).
    public int PedidoId { get; } = pedidoId;
    public int ClienteId { get; } = clienteId;
    public int SucursalId { get; } = sucursalId;
    public int EmpleadoId { get; } = empleadoId;
    public DateTime FechaPedido { get; } = fechaPedido;
}

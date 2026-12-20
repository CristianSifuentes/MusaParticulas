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

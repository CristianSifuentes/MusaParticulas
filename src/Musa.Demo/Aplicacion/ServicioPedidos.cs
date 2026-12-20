// Aplicacion/ServicioPedidos.cs · el CASO DE USO: coordina a los órganos sin hacer el trabajo de ninguno.
namespace Musa.Demo.Aplicacion;

// Lo que llega de afuera (una pantalla, una API): solo datos, ids y cantidades. Un DTO de entrada.
// No es un Pedido: todavía nadie verificó que el cliente o los productos existan.
public sealed record SolicitudPedido(int ClienteId, int SucursalId, int EmpleadoId,
                                     IReadOnlyList<(int ProductoId, int Cantidad)> Lineas);

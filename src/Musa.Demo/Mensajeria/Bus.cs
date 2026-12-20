// Mensajeria/Bus.cs · las HORMONAS de integración y el TORRENTE SANGUÍNEO que las lleva.
using System.Threading.Channels; // Channel: una cola asíncrona productor → consumidor, incluida en .NET

namespace Musa.Demo.Mensajeria;

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// record inmutable: una hormona liberada no se modifica. Su nombre va en PASADO: describe algo que YA ocurrió.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total);

// Mensajeria/Bus.cs · las HORMONAS de integración y el TORRENTE SANGUÍNEO que las lleva.
using System.Threading.Channels; // Channel: una cola asíncrona productor → consumidor, incluida en .NET

namespace Musa.Demo.Mensajeria;

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// record inmutable: una hormona liberada no se modifica. Su nombre va en PASADO: describe algo que YA ocurrió.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total);
// Lleva solo lo que un receptor necesita (qué productos y cuántos), no el Pedido entero:
// una tupla con nombres (ProductoId, Cantidad) por línea.
public sealed record PedidoEnviado(int PedidoId, int ClienteId, IReadOnlyList<(int ProductoId, int Cantidad)> Lineas);

// El contrato del torrente sanguíneo. Quien publica y quien escucha dependen de ESTO, no de un bus concreto.
public interface IBusDeEventos
{
    // ValueTask: como Task, pero sin crear un objeto cuando la operación termina al instante (casi siempre).
    // where T : notnull → no se publica un null: una hormona siempre es algo.
    ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull;
}

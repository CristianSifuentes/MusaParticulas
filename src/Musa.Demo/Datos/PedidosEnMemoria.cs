// Datos/PedidosEnMemoria.cs · el adaptador de IRepositorioPedidos. El demo NUNCA escribe en la base Musa.
using System.Collections.Concurrent; // ConcurrentDictionary
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Puertos;

namespace Musa.Demo.Datos;

public sealed class PedidosEnMemoria : IRepositorioPedidos
{
    // ConcurrentDictionary: un diccionario que varios hilos pueden leer y escribir a la vez sin corromperse.
    private readonly ConcurrentDictionary<int, Pedido> _pedidos = new();
    private int _ultimoId = 200; // Musa ya tiene 200 pedidos (MAX(PedidoID)): seguimos desde el 201
    private readonly Lock _transaccion = new(); // el candado hace de «transacción»: pedido y hormonas, juntos

    // { get; } = new(): una propiedad de solo lectura con su valor inicial. Una bandeja por repositorio.
    public BandejaDeSalida BandejaDeSalida { get; } = new();

    // Interlocked.Increment suma 1 y devuelve el nuevo valor en UNA operación atómica:
    // dos hilos a la vez nunca reciben el mismo número. (_ultimoId++ son tres pasos: leer, sumar, escribir.)
    public int SiguienteId() => Interlocked.Increment(ref _ultimoId);

    /// <summary>Una "transacción": el pedido y sus hormonas entran juntos o no entra nada. En SQL: INSERT/UPDATE Pedidos e
    /// INSERT BandejaDeSalida con la misma conexión y la misma transacción.</summary>
    public Task GuardarAsync(Pedido pedido, IReadOnlyList<IHormona>? hormonas = null, CancellationToken ct = default)
    {
        lock (_transaccion)
        {
            _pedidos[pedido.PedidoId] = pedido; // el indexador agrega o reemplaza: guardar dos veces no duplica
            // { Count: > 0 }: un patrón de propiedad. No es null Y tiene al menos una.
            if (hormonas is { Count: > 0 }) BandejaDeSalida.Encolar(hormonas);
        }
        return Task.CompletedTask; // la firma es asíncrona, el trabajo no: una tarea que ya terminó
    }

    // GetValueOrDefault: el pedido, o null si no existe (sin lanzar KeyNotFoundException).
    public Pedido? Obtener(int pedidoId) => _pedidos.GetValueOrDefault(pedidoId);

    // El diccionario no tiene orden: se ordena por id y ToList() entrega una COPIA (cambios futuros no la afectan).
    public IReadOnlyList<Pedido> Todos() => _pedidos.Values.OrderBy(p => p.PedidoId).ToList();
}

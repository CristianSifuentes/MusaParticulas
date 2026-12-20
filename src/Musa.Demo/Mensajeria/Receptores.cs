// Mensajeria/Receptores.cs · los ÓRGANOS que reaccionan a las hormonas. Ninguno conoce a Ventas.
using System.Collections.Concurrent;
using Musa.Demo.Datos;   // ILectorCatalogo
using Musa.Demo.Dominio; // Notificador, Cliente

namespace Musa.Demo.Mensajeria;

/// <summary>Célula Notificaciones: escucha hormonas y avisa al cliente por el canal que toque.</summary>
// Pide lo que necesita por constructor: el catálogo (para saber quién es el cliente) y TODOS los canales registrados.
public sealed class Notificaciones(ILectorCatalogo catalogo, IEnumerable<Notificador> canales)
{
    public async Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        // La hormona trae el id, no el cliente entero: el receptor busca lo que le falta.
        var cliente = (await catalogo.ClientesAsync(ct)).First(c => c.ClienteId == e.ClienteId);
        Ui.Hormona($"Notificaciones ← PedidoCreado #{e.PedidoId}");
        foreach (var canal in canales) // late binding: cada canal responde a su manera
            canal.Notificar(cliente, $"recibimos tu pedido #{e.PedidoId} por {Ui.Dinero(e.Total)}");
    }
}

/// <summary>Célula que llega DESPUÉS (escena 10): se suscribe sin tocar Ventas.</summary>
public sealed class ProgramaLealtad
{
    // Puntos por cliente. ConcurrentDictionary porque el bus entrega desde otro hilo.
    private readonly ConcurrentDictionary<int, int> _puntos = new();

    // La firma calza con Func<PedidoCreado, CancellationToken, Task>: por eso se puede pasar a Suscribir tal cual.
    public Task AlCrearseUnPedido(PedidoCreado e, CancellationToken ct)
    {
        var ganados = (int)(e.Total / 100m); // un punto por cada 100; (int) descarta los decimales
        // AddOrUpdate: si el cliente no tenía puntos, pone «ganados»; si tenía, suma. En un solo paso atómico.
        var total = _puntos.AddOrUpdate(e.ClienteId, ganados, (_, p) => p + ganados);
        Ui.Hormona($"Lealtad ← PedidoCreado #{e.PedidoId}: +{ganados} puntos al cliente {e.ClienteId} (total {total})");
        return Task.CompletedTask;
    }
}

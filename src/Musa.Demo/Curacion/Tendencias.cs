// Curacion/Tendencias.cs · el primer módulo de la plataforma con carpeta propia: lo que se recomienda, calculado, nunca escrito.
using System.Collections.Concurrent;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

// Un espacio de nombres propio: Curación es un contexto aparte (un módulo del monolito), no una pieza de Dominio.
namespace Musa.Demo.Curacion;

/// <summary>
/// Escena 22 · "Más vendidos" es una PROYECCIÓN: una vista que se calcula escuchando hormonas, nunca una columna
/// (EsBestseller) en Productos. Por eso se puede tirar y reconstruir desde la fuente de verdad, y nunca escribe
/// en catálogo ni en pedidos. Escucha PedidoEnviado (lo vendido y despachado), en silencio: no ensucia la consola.
/// Con un broker, la bandeja de entrada (escena 20) la protege de duplicados igual que a los demás receptores.
/// </summary>
public sealed class Tendencias
{
    // Concurrent: el bus entrega desde otro hilo mientras alguien puede estar leyendo el ranking.
    private readonly ConcurrentDictionary<int, int> _unidadesPorProducto = new();

    // La firma de cualquier receptor del bus: (evento, ct) → Task. No hay await adentro, así que devuelve una Task ya terminada.
    public Task AlEnviarseUnPedido(PedidoEnviado e, CancellationToken ct)
    {
        foreach (var (productoId, cantidad) in e.Lineas)
            // AddOrUpdate: si no existe, pone «cantidad»; si existe, aplica la función. Atómico respecto a otros hilos.
            _unidadesPorProducto.AddOrUpdate(productoId, cantidad, (_, actual) => actual + cantidad);
        return Task.CompletedTask;
    }

    public IReadOnlyList<(int ProductoId, int Unidades)> MasVendidos(int cuantos) =>
        // ThenBy: el desempate es parte del contrato. Sin él, dos productos empatados salen en el orden interno del diccionario.
        [.. _unidadesPorProducto.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(cuantos).Select(p => (p.Key, p.Value))];

    /// <summary>Tirar y reconstruir: desde los pedidos despachados (la fuente de verdad), sin tocarlos.</summary>
    // static: no parte de una instancia; FABRICA una nueva desde cero.
    public static Tendencias Reconstruir(IEnumerable<Pedido> pedidos)
    {
        var nueva = new Tendencias();
        // «is A or B»: patrón combinado (C# 9). Solo cuenta lo que de verdad salió: un pedido creado y no enviado no es una venta.
        foreach (var p in pedidos.Where(p => p.Estado is EstadoPedido.Enviado or EstadoPedido.Completado))
            // Se re-emite la misma hormona que habría llegado por el bus: una sola forma de sumar, en vivo o reconstruido.
            nueva.AlEnviarseUnPedido(new PedidoEnviado(p.PedidoId, p.ClienteId,
                [.. p.Lineas.Select(l => (l.ProductoId, l.Cantidad))]), CancellationToken.None);
        return nueva;
    }
}

/// <summary>
/// Una colección curada: una selección editorial con autor y fechas (una exposición tiene inicio y fin).
/// Patrocinada = alguien pagó por el lugar (un "Boost" de Artsper): se etiqueta siempre, nunca se mezcla en silencio con lo editorial.
/// Solo guarda IDs: si un producto deja de existir, la colección lo omite; el catálogo nunca se entera de que fue curado.
/// </summary>
public sealed record Coleccion(int ColeccionId, string Titulo, string Curador, DateTimeOffset Desde, DateTimeOffset Hasta,
                               IReadOnlyList<int> ProductoIds, bool Patrocinada = false)
{
    // Intervalo semiabierto [Desde, Hasta): el último instante no cuenta, así dos exposiciones seguidas no se pisan.
    public bool VigenteEn(DateTimeOffset momento) => Desde <= momento && momento < Hasta;

    public IReadOnlyList<Producto> Visibles(IEnumerable<Producto> catalogo)
    {
        var porId = catalogo.ToDictionary(p => p.ProductoId);
        // porId.ContainsKey como predicado (un grupo de métodos): solo pasan los IDs que el catálogo todavía tiene.
        return [.. ProductoIds.Where(porId.ContainsKey).Select(id => porId[id])];
    }

    public string Etiqueta => Patrocinada ? $"{Titulo} · PATROCINADA" : Titulo;
}

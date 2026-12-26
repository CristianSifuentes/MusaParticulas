// Escenas/E22_Curacion.cs · escena 22: lo que se recomienda nunca se escribe en el producto.
using Musa.Demo.Aplicacion;  // ServicioPedidos, SolicitudPedido
using Musa.Demo.Curacion;    // Tendencias, Coleccion
using Musa.Demo.Datos;       // ILectorCatalogo, IRepositorioPedidos
using Musa.Demo.Mensajeria;  // IBusDeEventos
using Musa.Demo.Salida;      // RelojManual

namespace Musa.Demo.Escenas;

// Tendencias llega por constructor: es la MISMA instancia que Program suscribió al bus (Singleton).
public sealed class E22_Curacion(ServicioPedidos pedidos, IBusDeEventos bus, Tendencias tendencias,
                                 IRepositorioPedidos repositorio, ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 22;
    public string Titulo => "Curación como proyección: lo que se recomienda nunca se escribe en el producto";
    public string Idea => "«Más vendidos», «tendencias» y «galería de la semana» son vistas que se calculan escuchando hechos. Se pueden tirar y reconstruir.";
    public string Analogia => "Detección de quórum: muchas señales pequeñas, sumadas, cambian lo que ve toda la colonia. Ninguna bacteria lleva escrito «soy tendencia».";
    public (string, string) Entrevista => (
        "¿Dónde guardas «más vendidos»? ¿Una columna en Productos?",
        "No. Es una proyección: un receptor que escucha PedidoEnviado y mantiene su propia vista, fuera del sistema "
        + "operacional. Como no es la fuente de verdad, la puedo tirar y reconstruir desde los pedidos. Las colecciones curadas "
        + "guardan solo IDs y fechas, y lo patrocinado se etiqueta: nunca se mezcla en silencio con lo editorial.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("La regla: la curación solo LEE");
        Ui.Info("✗ Productos.EsBestseller, Productos.EsRecomendado, Productos.Orden: cada idea de marketing, una migración y un UPDATE masivo");
        Ui.Info("✓ Un receptor de PedidoEnviado que mantiene su propia vista; colecciones que guardan IDs y fechas");

        Ui.Paso("Más vendidos, en vivo, desde el bus");
        var porId = (await catalogo.ProductosAsync(ct)).ToDictionary(p => p.ProductoId);
        // new(…) sin el tipo dentro del arreglo: C# sabe que cada elemento es una SolicitudPedido (target-typed new).
        foreach (var solicitud in new SolicitudPedido[] { new(8, 4, 4, [(22, 3), (36, 1)]), new(6, null, null, [(22, 2), (2, 1)]), new(94, 1, 1, [(36, 2)]) })
        {
            var r = await pedidos.CrearAsync(solicitud, ct);
            if (r.Exito) await pedidos.EnviarAsync(r.Valor!.PedidoId, ct);
        }
        await bus.EsperarInactivoAsync(ct); // la proyección se actualiza en otro hilo: hay que esperar a que el bus se vacíe
        var enVivo = tendencias.MasVendidos(5);
        foreach (var (productoId, unidades) in enVivo)
            Ui.Ok($"{unidades,3} u.  #{productoId,-3} {porId.GetValueOrDefault(productoId)?.NombreProducto ?? "(ya no está en el catálogo)"}");
        Ui.Nota("Si corriste las escenas anteriores, sus envíos también cuentan: Curación escucha a todo el organismo.");

        Ui.Paso("Tirar la proyección y reconstruirla desde la fuente de verdad");
        var reconstruida = Tendencias.Reconstruir(repositorio.Todos()).MasVendidos(5);
        Ui.Info($"Reconstruida desde los {repositorio.Todos().Count} pedidos guardados: {string.Join(" · ", reconstruida.Select(t => $"#{t.ProductoId}={t.Unidades}"))}");
        // SequenceEqual: mismos elementos en el mismo orden (las tuplas se comparan por valor).
        if (reconstruida.SequenceEqual(enVivo)) Ui.Ok("Coincide con la vista en vivo: la proyección es desechable");
        else Ui.Mal("No coincide: algún envío no quedó en los pedidos guardados (eso es justo lo que una bandeja de salida evitaría)");
    }
}

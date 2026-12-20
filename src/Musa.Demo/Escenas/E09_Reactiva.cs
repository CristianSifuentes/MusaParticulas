// Escenas/E09_Reactiva.cs · escena 9: los eventos como un flujo en el tiempo, con Rx.NET.

namespace Musa.Demo.Escenas;

// Lo que viaja por el flujo: una venta inventada a partir de un producto real.
public sealed record VentaEnVivo(int Numero, string Producto, int Cantidad, decimal Total);

/// <summary>Un IObserver&lt;T&gt; escrito a mano: los tres mensajes que puede recibir un receptor.</summary>
public sealed class ObservadorVentasGrandes : IObserver<VentaEnVivo>
{
    public void OnNext(VentaEnVivo v) => Ui.Hormona($"Venta grande #{v.Numero}: {v.Cantidad} × {v.Producto} = {Ui.Dinero(v.Total)}");
    public void OnError(Exception error) => Ui.Mal($"El flujo falló: {error.Message}");
    public void OnCompleted() => Ui.Info("Observador de ventas grandes: fin del flujo.");
}

public sealed class E09_Reactiva : IEscena
{
    public int Numero => 9;
    public string Titulo => "Programación reactiva con Rx.NET";
    public string Idea => "Los eventos son un flujo en el tiempo; se filtran y transforman con operadores, como LINQ.";
    public string Analogia => "Un receptor que no responde a cada molécula, sino a la concentración en el tiempo (umbral, ritmo).";
    public (string, string) Entrevista => (
        "¿Diferencia entre IEnumerable<T> e IObservable<T>?",
        "IEnumerable es pull: yo pido el siguiente. IObservable es push: el flujo me avisa (OnNext/OnError/OnCompleted). "
        + "Rx da operadores con tiempo (Throttle, Buffer) que LINQ no tiene.");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

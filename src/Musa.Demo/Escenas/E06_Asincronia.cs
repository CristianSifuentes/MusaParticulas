// Escenas/E06_Asincronia.cs · escena 6: esperar sin bloquear (async/await), varias esperas a la vez y cancelar.
using Musa.Demo.Datos;    // ILectorCatalogo

namespace Musa.Demo.Escenas;

public sealed class E06_Asincronia(ILectorCatalogo catalogo) : IEscena
{
    public int Numero => 6;
    public string Titulo => "Programación asíncrona: async/await, Task.WhenAll, CancellationToken";
    public string Idea => "Mientras esperas E/S (base de datos, red), el hilo queda libre para otra cosa.";
    public string Analogia => "La célula manda una señal y sigue viviendo; no se congela esperando la respuesta.";
    public (string, string) Entrevista => (
        "¿Por qué no usar .Result o .Wait()?",
        "Bloquean un hilo esperando E/S (desperdicio) y en contextos con SynchronizationContext pueden causar "
        + "deadlock. Se usa await de punta a punta; y nunca async void salvo en manejadores de eventos.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso($"Cargar los 7 catálogos · origen: {catalogo.Origen}");
        return Task.CompletedTask;
    }
}

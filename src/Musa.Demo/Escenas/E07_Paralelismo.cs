// Escenas/E07_Paralelismo.cs · escena 7: esperar (E/S, async) no es lo mismo que calcular en paralelo (CPU).
using Musa.Demo.Dominio;  // Producto

namespace Musa.Demo.Escenas;

public sealed class E07_Paralelismo : IEscena
{
    public int Numero => 7;
    public string Titulo => "Asíncrono vs. paralelo: E/S vs. CPU";
    public string Idea => "Asíncrono = esperar sin bloquear (E/S). Paralelo = repartir cálculo entre núcleos (CPU).";
    public string Analogia => "Asíncrono: una célula espera una hormona sin detenerse. Paralelo: un tejido de muchas células trabajando a la vez.";
    public (string, string) Entrevista => (
        "¿Usarías Task.Run para llamar a la base de datos en ASP.NET Core?",
        "No: la base de datos es E/S y ya tiene API async; Task.Run solo movería la espera a otro hilo del pool. "
        + "Task.Run/Parallel son para trabajo de CPU, como recalcular millones de líneas.");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

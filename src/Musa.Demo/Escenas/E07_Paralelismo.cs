// Escenas/E07_Paralelismo.cs · escena 7: esperar (E/S, async) no es lo mismo que calcular en paralelo (CPU).
using Musa.Demo.Dominio;  // Producto

namespace Musa.Demo.Escenas;

public sealed class E07_Paralelismo
{
    public int Numero => 7;
    public string Titulo => "Asíncrono vs. paralelo: E/S vs. CPU";
    public string Idea => "Asíncrono = esperar sin bloquear (E/S). Paralelo = repartir cálculo entre núcleos (CPU).";
    public string Analogia => "Asíncrono: una célula espera una hormona sin detenerse. Paralelo: un tejido de muchas células trabajando a la vez.";
}

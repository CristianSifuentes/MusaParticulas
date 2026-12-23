// Escenas/E13_Organigrama.cs · escena 13: un organigrama que Musa no tiene, recorrido con recursividad.

namespace Musa.Demo.Escenas;

public sealed class E13_Organigrama : IEscena
{
    public int Numero => 13;
    public string Titulo => "Organigrama: jefes, empleados y recursividad";
    public string Idea => "Un árbol es un nodo más sus subárboles: una función que se llama a sí misma lo recorre sin saber cuántos niveles tiene.";
    public string Analogia => "Linaje celular: cada célula solo sabe cuál es su madre; el tejido completo aparece al preguntar \"¿y tus hijas?\" una y otra vez.";
    public (string, string) Entrevista => (
        "¿Cuándo usas recursión y cuándo un ciclo?",
        "Recursión cuando la estructura es recursiva (un árbol: cada subárbol es un árbol). Un ciclo cuando es una cadena "
        + "(subir a los jefes es una línea). Siempre con caso base y guardia de ciclos: en .NET un StackOverflow no se puede "
        + "atrapar y tumba el proceso; en SQL la CTE recursiva se corta con MAXRECURSION (100 por defecto).");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

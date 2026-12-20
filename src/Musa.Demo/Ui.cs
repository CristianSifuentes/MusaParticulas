// Ui.cs · la única voz de la consola: todo lo que se escribe en pantalla pasa por aquí.
namespace Musa.Demo; // namespace "de archivo" (C# 10): todo el archivo vive en Musa.Demo, sin llaves extra

/// <summary>Salida de consola con colores. Un solo lugar para el "cómo se ve" (cohesión).</summary>
public static class Ui // static: no se crea con "new" ni se hereda; solo agrupa funciones
{
    // "=>" (expression-bodied): un método de una sola expresión, sin llaves ni return.
    // $"…" interpola valores entre llaves; new string('═', n) repite el carácter n veces;
    // Math.Max(3, …) evita un número negativo cuando el texto es muy largo.
    public static void Encabezado(string texto) =>
        Escribir(ConsoleColor.Cyan, $"\n══ {texto} {new string('═', Math.Max(3, 66 - texto.Length))}");

    // private: nadie fuera de Ui escribe en consola por su cuenta.
    private static void Escribir(ConsoleColor color, string texto)
    {
        var previo = Console.ForegroundColor; // guarda el color actual…
        Console.ForegroundColor = color;      // …pinta…
        Console.WriteLine(texto);
        Console.ForegroundColor = previo;     // …y lo devuelve: la terminal queda como estaba
    }
}

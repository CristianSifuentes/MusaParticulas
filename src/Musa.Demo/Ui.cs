// Ui.cs · la única voz de la consola: todo lo que se escribe en pantalla pasa por aquí.
using System.Globalization; // CultureInfo

namespace Musa.Demo; // namespace "de archivo" (C# 10): todo el archivo vive en Musa.Demo, sin llaves extra

/// <summary>Salida de consola con colores. Un solo lugar para el "cómo se ve" (cohesión).</summary>
public static class Ui // static: no se crea con "new" ni se hereda; solo agrupa funciones
{
    // Más adelante varios hilos (el bus, Rx, Parallel) escribirán a la vez. Sin candado, el color
    // de un mensaje se mezcla con el texto de otro. Lock es el candado dedicado de .NET 9+;
    // static readonly: uno solo para toda la app, y nadie lo cambia por otro. new() toma el tipo de la izquierda.
    private static readonly Lock Candado = new();

    // "=>" (expression-bodied): un método de una sola expresión, sin llaves ni return.
    // $"…" interpola valores entre llaves; new string('═', n) repite el carácter n veces;
    // Math.Max(3, …) evita un número negativo cuando el texto es muy largo.
    public static void Encabezado(string texto) =>
        Escribir(ConsoleColor.Cyan, $"\n══ {texto} {new string('═', Math.Max(3, 66 - texto.Length))}");

    // La explicación de cada escena: la idea en una frase y su analogía.
    public static void Concepto(string idea, string analogia)
    {
        Escribir(ConsoleColor.White, $"  Idea:     {idea}");
        Escribir(ConsoleColor.DarkCyan, $"  Analogía: {analogia}");
    }

    // Un color y un símbolo por tipo de mensaje: quien mira la consola sabe qué pasó sin leerlo todo.
    public static void Paso(string texto) => Escribir(ConsoleColor.White, $"\n▸ {texto}");
    public static void Info(string texto) => Escribir(ConsoleColor.Gray, $"   {texto}");
    public static void Ok(string texto) => Escribir(ConsoleColor.Green, $"   ✓ {texto}");
    public static void Mal(string texto) => Escribir(ConsoleColor.Red, $"   ✗ {texto}");
    public static void Hormona(string texto) => Escribir(ConsoleColor.Magenta, $"   ⚡ {texto}");
    public static void Nota(string texto) => Escribir(ConsoleColor.DarkYellow, $"   💡 {texto}");

    // La pregunta de entrevista con la que cierra cada escena, y cómo responderla.
    public static void Entrevista(string pregunta, string respuesta)
    {
        Escribir(ConsoleColor.Yellow, $"\n  🎤 Entrevista: {pregunta}");
        Escribir(ConsoleColor.DarkYellow, $"     Responde:  {respuesta}");
    }

    // decimal (no double) para dinero: 0.1 + 0.2 da exactamente 0.3. InvariantCulture: $1,234.56
    // en cualquier máquina; sin ella, una PC configurada en español de España mostraría $1.234,56.
    public static string Dinero(decimal monto) => monto.ToString("$#,##0.00", CultureInfo.InvariantCulture);

    /// <summary>La moneda base se sigue viendo como siempre ("$873.97"); cualquier otra se nombra ("140,000.00 CLP").</summary>
    // Una sobrecarga: Dominio.Dinero con el namespace, porque dentro de Ui «Dinero» ya es el nombre de este método.
    public static string Dinero(Contratos.Dinero d) => d.Moneda == Contratos.Dinero.MonedaBase ? Dinero(d.Monto) : d.ToString();

    // private: nadie fuera de Ui escribe en consola por su cuenta.
    private static void Escribir(ConsoleColor color, string texto)
    {
        lock (Candado) // un hilo a la vez: color + texto + restaurar, como una sola unidad
        {
            var previo = Console.ForegroundColor; // guarda el color actual…
            Console.ForegroundColor = color;      // …pinta…
            Console.WriteLine(texto);
            Console.ForegroundColor = previo;     // …y lo devuelve: la terminal queda como estaba
        }
    }
}

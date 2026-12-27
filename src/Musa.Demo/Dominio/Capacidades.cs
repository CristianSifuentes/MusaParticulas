// Dominio/Capacidades.cs · lo que una categoría ES (frágil, original), dicho como dato y no como un id dentro de una regla.
namespace Musa.Demo.Dominio;

// Escena 39 · cierra R6. Las reglas de envío preguntaban «¿la categoría es 1, 2 o 5?». Ahora preguntan «¿es frágil?».
// Qué categoría es frágil u original es un DATO de referencia (en SQL: CategoriaCapacidades (CategoriaID, Capacidad)),
// no una regla: una categoría nueva («Vitrales») se marca frágil agregando una fila, sin tocar ninguna regla.

// static class con const: un nombre en vez de una cadena suelta. Una errata en el nombre (Capacidad.Fragl) no compila;
// una errata en la cadena («fragil» sin tilde) compilaría y fallaría en silencio.
public static class Capacidad
{
    public const string Fragil = "frágil";
    public const string Original = "original";
}

// Constructor primario: recibe el dato (categoría → sus capacidades). IReadOnly… de punta a punta: nadie lo cambia después.
public sealed class CapacidadesPorCategoria(IReadOnlyDictionary<int, IReadOnlySet<string>> porCategoria)
{
    private static readonly IReadOnlySet<string> Ninguna = new HashSet<string>();

    /// <summary>
    /// Caso más simple: los datos de referencia de HOY, en un solo lugar y con nombre (antes, repartidos como ids dentro de
    /// cada regla). 1 Pintura · 2 Escultura · 3 Fotografía · 5 Cerámica. Cargarlos de la base es un adaptador, no otra regla.
    /// </summary>
    // static readonly: una sola instancia para todo el programa. El inicializador de diccionario ([1] = …) se lee como una tabla.
    public static readonly CapacidadesPorCategoria DeHoy = new(new Dictionary<int, IReadOnlySet<string>>
    {
        [1] = new HashSet<string> { Capacidad.Fragil, Capacidad.Original },
        [2] = new HashSet<string> { Capacidad.Fragil, Capacidad.Original },
        [3] = new HashSet<string> { Capacidad.Original },
        [5] = new HashSet<string> { Capacidad.Fragil },
    });

    // GetValueOrDefault da null si la categoría no está; ?? lo cambia por «ninguna». Hacia afuera nunca sale un null.
    public IReadOnlySet<string> De(int categoriaId) => porCategoria.GetValueOrDefault(categoriaId) ?? Ninguna;
}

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
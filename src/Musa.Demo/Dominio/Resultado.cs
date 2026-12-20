// Dominio/Resultado.cs · cómo responde una célula a un mensaje: «sí» o «no, porque…».
// Una regla de negocio que no se cumple NO es una excepción: es una respuesta normal.
// Las excepciones quedan para errores de programación (un null inesperado, un índice fuera de rango).
namespace Musa.Demo.Dominio; // la carpeta Dominio/ se refleja en el namespace

// record struct: un valor pequeño que se copia (no se comparte), con igualdad, ToString y constructor gratis.
// readonly: nadie puede cambiar Exito ni Error después de crearlo. string?: el error puede no existir.
/// <summary>Respuesta de una célula a un mensaje: aceptado o rechazado por la membrana.</summary>
public readonly record struct Resultado(bool Exito, string? Error)
{
    // Fábricas con nombre: se lee Resultado.Ok() o Resultado.Falla("…"), no new(true, null).
    public static Resultado Ok() => new(true, null);
    public static Resultado Falla(string error) => new(false, error);
}

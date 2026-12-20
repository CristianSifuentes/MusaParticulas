// Escenas/E05_Inyeccion.cs · escena 5: inyección de dependencias y los tres tiempos de vida.

namespace Musa.Demo.Escenas;

// Marcadores para ver los tiempos de vida con un Id corto.
// Cada instancia nace con su propio Guid; [..8] toma los primeros 8 caracteres (un rango, C# 8).
public abstract class Operacion { public string Id { get; } = Guid.NewGuid().ToString()[..8]; }
// Clases sin cuerpo: «class X : Base;» (C# 12). Solo existen para registrarse con lifetimes distintos.
public sealed class OperacionSingleton : Operacion;
public sealed class OperacionScoped : Operacion;
public sealed class OperacionTransient : Operacion;

public sealed class E05_Inyeccion : IEscena
{
    public int Numero => 5;
    public string Titulo => "Inyección de dependencias y lifetimes";
    public string Idea => "Las clases piden lo que necesitan en el constructor; el contenedor decide qué y cuántas veces crear.";
    public string Analogia => "El torrente sanguíneo reparte nutrientes: la célula no fabrica su glucosa, la recibe.";
    public (string, string) Entrevista => (
        "¿Qué pasa si un Singleton recibe un servicio Scoped?",
        "Es una 'dependencia cautiva': el Scoped queda vivo para siempre dentro del Singleton (p. ej. un DbContext "
        + "compartido entre peticiones). Con ValidateScopes el contenedor lo detecta y lanza excepción.");

    // Nada que esperar en toda la escena: no es async y termina con Task.CompletedTask.
    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Dos scopes (piensa: dos peticiones HTTP); en cada uno pedimos cada servicio dos veces");
        return Task.CompletedTask;
    }
}

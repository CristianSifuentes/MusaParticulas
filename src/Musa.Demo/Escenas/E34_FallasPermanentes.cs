// Escenas/E34_FallasPermanentes.cs · escena 34: el receptor dice qué pasó; la política decide.
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Escenas;

public sealed class E34_FallasPermanentes : IEscena
{
    public int Numero => 34;
    public string Titulo => "Lo permanente no se reintenta: el receptor dice qué pasó, la política decide";
    public string Idea => "Reintentar sirve para lo pasajero. Un cliente que no existe no va a aparecer al tercer intento: se declara permanente y va directo a mensajes muertos.";
    public string Analogia => "El sistema inmune distingue una herida que sana sola de un cuerpo extraño que no se va a disolver: a la primera le da tiempo, al segundo lo encapsula de inmediato.";
    public (string, string) Entrevista => (
        "¿Todos los errores de un consumidor se reintentan?",
        "No. Separo pasajeros (timeout, servicio caído) de permanentes (dato inválido, entidad que no existe). El código que conoce el "
        + "dominio dice cuál es, con un tipo de excepción propio; la política de reintentos decide qué hace con él. Lo permanente va "
        + "directo a mensajes muertos: no gasta reintentos, no retrasa la fila y llega antes a una persona.");

    // Sin async hasta el paso 18: un método async sin ningún await es la advertencia CS1998.
    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · lo que dejó escrito la escena 28");
        Ui.Info("Notificaciones buscaba al cliente con First(): si no existía, «Sequence contains no matching element» (un error del runtime, en inglés).");
        Ui.Info("La política reintentaba 3 veces con espera creciente algo que nunca iba a funcionar.");

        Ui.Paso("1 · El receptor dice QUÉ pasó, con nombre");
        Ui.Ok("Notificaciones: FirstOrDefault(...) ?? throw new FallaPermanente(\"el cliente 999 no existe\")");
        Ui.Nota("El receptor no decide si se reintenta: solo dice que reintentar no cambiaría nada.");
        return Task.CompletedTask;
    }
}

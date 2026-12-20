// Escenas/E02_Oop.cs · escena 2: los cuatro pilares de la orientación a objetos, sobre el descuento.
using Musa.Demo.Dominio; // Pedido, Notificador, CalculadoraDescuentos

namespace Musa.Demo.Escenas;

public sealed class E02_Oop : IEscena
{
    public int Numero => 2;
    public string Titulo => "OOP: encapsulamiento, abstracción, herencia, polimorfismo";
    public string Idea => "Cuatro herramientas para que cada pieza oculte detalles y se pueda reemplazar.";
    public string Analogia => "Membrana (encapsular), órgano visto por fuera (abstraer), ADN heredado, células distintas ante la misma hormona.";
    public (string, string) Entrevista => (
        "¿Diferencia entre encapsulamiento y abstracción?",
        "Encapsular es ESCONDER el estado y proteger sus reglas (set privado, validación). "
        + "Abstraer es MOSTRAR solo lo esencial (una interfaz). Uno protege, el otro simplifica.");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

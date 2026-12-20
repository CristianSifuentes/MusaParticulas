// Escenas/E01_AlanKay.cs · escena 1: los objetos son células que se mandan mensajes (Alan Kay).
using Musa.Demo.Dominio; // Pedido, Resultado, Notificador

namespace Musa.Demo.Escenas;

// ": IEscena": desde ahora la reflexión del cascarón la encuentra y aparece en el menú.
public sealed class E01_AlanKay : IEscena
{
    public int Numero => 1;
    public string Titulo => "Alan Kay: objetos = células que se mandan mensajes";
    public string Idea => "Un objeto protege su estado y solo responde a mensajes; nadie le mete la mano.";
    public string Analogia => "El Pedido es una célula: la membrana decide qué entra; las líneas son su citoplasma.";
    // (string, string) sin nombres: los nombres de una tupla no cuentan para implementar la interfaz,
    // que dice (string Pregunta, string Respuesta). Program los usa igual: escena.Entrevista.Pregunta.
    public (string, string) Entrevista => (
        "¿Qué quiso decir Alan Kay con 'la gran idea es el mensaje'?",
        "Que lo importante no son las clases sino la comunicación: estado privado + mensajes + late binding. "
        + "Quien envía no sabe cómo responde el receptor; eso permite cambiar piezas sin romper el sistema.");

    // Por ahora no hace nada: una escena vacía que ya se puede elegir en el menú.
    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

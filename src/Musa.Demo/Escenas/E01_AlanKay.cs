// Escenas/E01_AlanKay.cs · escena 1: los objetos son células que se mandan mensajes (Alan Kay).
using Musa.Demo.Dominio; // Pedido, Resultado, Notificador

namespace Musa.Demo.Escenas;

// Todavía no dice ": IEscena": primero aprende a presentarse, miembro por miembro.
public sealed class E01_AlanKay
{
    public int Numero => 1;
    public string Titulo => "Alan Kay: objetos = células que se mandan mensajes";
    public string Idea => "Un objeto protege su estado y solo responde a mensajes; nadie le mete la mano.";
    public string Analogia => "El Pedido es una célula: la membrana decide qué entra; las líneas son su citoplasma.";
}

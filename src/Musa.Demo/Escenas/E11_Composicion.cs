// Escenas/E11_Composicion.cs · escena 11: el envío se arma juntando piezas, no heredando de un árbol.
using Musa.Demo.Dominio; // CotizadorEnvio, ICargoEnvio, ContextoEnvio

namespace Musa.Demo.Escenas;

public sealed class E11_Composicion
{
    public int Numero => 11;
    public string Titulo => "Composición sobre herencia";
    public string Idea => "Arma el comportamiento juntando piezas pequeñas, en vez de heredar de un árbol cada vez más profundo.";
    public string Analogia => "Una célula no hereda 'célula-con-mitocondria-y-cilios': TIENE mitocondrias y TIENE cilios, y los combina.";
}

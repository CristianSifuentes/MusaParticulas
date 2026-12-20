// Escenas/E11_Composicion.cs · escena 11: el envío se arma juntando piezas, no heredando de un árbol.
using Musa.Demo.Dominio; // CotizadorEnvio, ICargoEnvio, ContextoEnvio

namespace Musa.Demo.Escenas;

public sealed class E11_Composicion : IEscena
{
    public int Numero => 11;
    public string Titulo => "Composición sobre herencia";
    public string Idea => "Arma el comportamiento juntando piezas pequeñas, en vez de heredar de un árbol cada vez más profundo.";
    public string Analogia => "Una célula no hereda 'célula-con-mitocondria-y-cilios': TIENE mitocondrias y TIENE cilios, y los combina.";
    public (string, string) Entrevista => (
        "¿Por qué se dice 'composición sobre herencia'?",
        "La herencia acopla al hijo con los detalles del padre y explota en combinaciones (Frágil×Internacional×Asegurado). "
        + "Componer piezas con una interfaz permite mezclarlas, cambiarlas en ejecución y probarlas solas. Heredo solo si hay un 'es-un' real y estable.");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

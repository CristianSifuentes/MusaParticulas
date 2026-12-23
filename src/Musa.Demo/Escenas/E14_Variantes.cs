// Escenas/E14_Variantes.cs · escena 14: llega la variante, y la tienda sigue vendiendo lo de siempre.

namespace Musa.Demo.Escenas;

public sealed class E14_Variantes : IEscena
{
    public int Numero => 14;
    public string Titulo => "Llega la variante: vender formatos y ediciones sin reescribir la tienda";
    public string Idea => "El producto es la idea; la variante es lo que se vende. El caso viejo pasa a ser el caso más simple del modelo nuevo.";
    public string Analogia => "Un gen, varias isoformas: el mismo gen (producto) se expresa como proteínas distintas (A4, A3, original, lámina) sin mutar el genoma.";
    public (string, string) Entrevista => (
        "Vendes piezas únicas y mañana quieren tallas. ¿Por qué no una columna Talla en Productos?",
        "Porque la talla es UN atributo de UNA línea de negocio; lo que se vende es la variante, con su precio, stock y SKU. "
        + "La pieza única es una variante que hereda el id del producto: pedidos, escenas e inventario no cambian, "
        + "y la base migra con expandir y contraer sin dejar de vender. Antes de tocar nada, fijo lo actual con pruebas.");

    public Task EjecutarAsync(CancellationToken ct) => Task.CompletedTask;
}

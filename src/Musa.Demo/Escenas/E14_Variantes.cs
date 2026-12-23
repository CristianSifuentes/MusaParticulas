// Escenas/E14_Variantes.cs · escena 14: llega la variante, y la tienda sigue vendiendo lo de siempre.
using System.Text.RegularExpressions; // [GeneratedRegex]
using Musa.Demo.Datos;                // ILectorCatalogo, ILectorVariantes, VariantesEnMemoria
using Musa.Demo.Dominio;              // Pedido, Variante

namespace Musa.Demo.Escenas;

// partial: el generador de regex escribe la otra mitad de la clase al compilar.
public sealed partial class E14_Variantes(ILectorCatalogo catalogo, ILectorVariantes variantes) : IEscena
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

    // [GeneratedRegex]: el patrón se compila a C# al construir el proyecto, no al ejecutar. Formatos (A4), medidas (50x70),
    // packs (x20) y juegos (12 Colores): las variantes que Musa escondía en el nombre.
    [GeneratedRegex(@"\b(A\d|\d+x\d+|x\d+|\d+ Colores)\b")]
    private static partial Regex VarianteEscondida();

    public async Task EjecutarAsync(CancellationToken ct)
    {
        var productos = await catalogo.ProductosAsync(ct);
        var todas = await variantes.VariantesAsync(ct);

        Ui.Paso("Auditoría · Musa ya escondía variantes en el NOMBRE del producto");
        foreach (var p in productos.Where(p => VarianteEscondida().IsMatch(p.NombreProducto)))
            Ui.Info($"#{p.ProductoId,-3} {p.NombreProducto,-34} ← «{VarianteEscondida().Match(p.NombreProducto).Value}» es un atributo, no parte del nombre");
        Ui.Nota("Hoy, para vender el bloc en A3, habría que dar de alta OTRO producto con otro nombre.");

        Ui.Paso($"Expandir · {productos.Count} productos → {todas.Count} variantes");
        Ui.Info($"{todas.Count(v => v.HeredaElId)} variantes heredan el id de su producto (lo de siempre) · "
                + $"{todas.Count(v => !v.HeredaElId)} son nuevas, desde la #{VariantesEnMemoria.PrimeraNueva}");
        // Solo los productos con más de una variante: ahí está lo nuevo.
        foreach (var grupo in todas.GroupBy(v => v.ProductoId).Where(g => g.Count() > 1))
        {
            Ui.Info($"Producto #{grupo.Key}:");
            foreach (var v in grupo)
                Ui.Info($"   variante #{v.VarianteId,-5} {v.Sku,-16} {v.Descripcion,-52} {Ui.Dinero(v.Precio),10} · stock {v.Stock}");
        }
        Ui.Nota("Dato real de Musa: el óleo «original» tiene stock 399 y la categoría dice \"obras originales\". "
                + "Es una pregunta para el cliente (Descubrimiento), no un if en el código.");
    }
}

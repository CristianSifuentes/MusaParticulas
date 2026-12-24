// Escenas/E18_Ejemplar.cs · escena 18: una obra única nunca se vende dos veces.
using Musa.Demo.Dominio;             // Ejemplar, Pedido, Variante
using Musa.Demo.Mensajeria;          // Inventario

namespace Musa.Demo.Escenas;

public sealed class E18_Ejemplar(Inventario inventario) : IEscena
{
    public int Numero => 18;
    public string Titulo => "Ejemplar y reserva: una obra única nunca se vende dos veces";
    public string Idea => "Un contador dice cuántas quedan; un ejemplar dice cuál. Y apartarlo tiene que ser atómico: entre muchos a la vez, gana uno.";
    public string Analogia => "Un receptor y una sola molécula: muchas hormonas compiten, pero el sitio de unión admite una. Las demás siguen de largo.";
    public (string, string) Entrevista => (
        "Dos personas compran la misma obra única en el mismo segundo. ¿Cómo evitas venderla dos veces?",
        "No con un if que lee y luego escribe: entre la lectura y la escritura entra el otro. La reserva es una operación atómica "
        + "(compare-and-set en memoria; en SQL, UPDATE condicional con @@ROWCOUNT = 1 o un índice UNIQUE). Vence si el carrito se "
        + "abandona, se confirma al vender y, si el pedido la rechaza, se libera. Y lo pruebo con cientos de compradores concurrentes.");

    // Ejemplos (no son datos de Musa): una acuarela original única y una foto en edición de 5, firmada.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Foto = new(1005, 15, "FOTO-001-ED5", "Fotografía Salar de Uyuni",
        new Dictionary<string, string> { ["edición"] = "numerada de 5, firmada" }, 599.99m, 5, PorEjemplar: true);

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · hoy todo se cuenta con un número");
        Ui.Info($"Inventario: la acuarela (variante 2) tiene stock {await inventario.StockDeAsync(2, ct)}. ¿Cuál de las {await inventario.StockDeAsync(2, ct)} se lleva el cliente? El número no lo sabe.");
        Ui.Nota("Para un bloc de acuarela da igual cuál. Para una foto firmada 3/5 o un original, NO: cada unidad es una obra distinta.");

        Ui.Paso("Ejemplares (EJEMPLO, no datos de Musa)");
        var edicion = Ejemplar.Edicion(5101, Foto.VarianteId, 5);
        var unica = Ejemplar.Unico(5001, Acuarela.VarianteId);
        Ui.Info($"{Foto.Descripcion}: {string.Join(", ", edicion.Select(e => e.Numeracion))}");
        Ui.Info($"{Acuarela.Descripcion}: {unica.Numeracion}");

        Ui.Paso("La membrana del Pedido");
        var p = new Pedido(909, 8, 4, 4, DateTime.Now);
        Ui.Mal($"AgregarLinea(foto, 1)        → {p.AgregarLinea(Foto, 1).Error}");
        p.AgregarEjemplar(Foto, edicion[2]);
        Ui.Ok($"AgregarEjemplar(foto, 3/5)   → {p.Lineas[0].Descripcion}");
        Ui.Mal($"AgregarEjemplar(foto, 3/5)   → {p.AgregarEjemplar(Foto, edicion[2]).Error}");
        Ui.Nota("El pedido sabe que no tiene la 3/5 dos veces. Que NADIE MÁS la tenga no lo puede saber él: eso es la reserva.");
    }
}

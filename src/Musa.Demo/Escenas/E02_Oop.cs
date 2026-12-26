// Escenas/E02_Oop.cs · escena 2: los cuatro pilares de la orientación a objetos, sobre el descuento.
using Musa.Demo.Datos;   // ILectorCatalogo
using Musa.Demo.Dominio; // Pedido, Notificador, CalculadoraDescuentos
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

// Una declaración larga se parte después de una coma; la segunda línea se alinea con la primera.
public sealed class E02_Oop(ILectorCatalogo catalogo, CalculadoraDescuentos descuentos,
                            IEnumerable<Notificador> canales) : IEscena
{
    public int Numero => 2;
    public string Titulo => "OOP: encapsulamiento, abstracción, herencia, polimorfismo";
    public string Idea => "Cuatro herramientas para que cada pieza oculte detalles y se pueda reemplazar.";
    public string Analogia => "Membrana (encapsular), órgano visto por fuera (abstraer), ADN heredado, células distintas ante la misma hormona.";
    public (string, string) Entrevista => (
        "¿Diferencia entre encapsulamiento y abstracción?",
        "Encapsular es ESCONDER el estado y proteger sus reglas (set privado, validación). "
        + "Abstraer es MOSTRAR solo lo esencial (una interfaz). Uno protege, el otro simplifica.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Encapsulamiento: la regla vive dentro del Pedido");
        // .First(condición): el primer elemento que cumple; lanza si no hay ninguno (el 22 siempre está).
        var bloc = (await catalogo.ProductosAsync(ct)).First(p => p.ProductoId == 22);
        // Argumentos posicionales: pedido 102, cliente 8 (Luciana), sucursal 4, empleado 4.
        var pedido = new Pedido(902, 8, 4, 4, DateTime.Now);
        pedido.AgregarLinea(bloc, 2);
        // La escena INTENTA romper la regla; la célula la defiende desde adentro.
        var r = pedido.AplicarDescuento(-50m);
        Ui.Mal($"AplicarDescuento(-50) → {r.Error}");

        Ui.Paso("Abstracción: quien lee el catálogo solo ve ILectorCatalogo");
        Ui.Info($"Origen real ahora mismo: {catalogo.Origen}");

        Ui.Paso("Herencia: NotificadorEmail y NotificadorWhatsApp heredan Notificar() y el contador");
        foreach (var c in canales)
            // GetType(): la clase real. BaseType: de quién hereda. Enviados: una propiedad que la hija no declaró.
            Ui.Info($"{c.GetType().Name,-20} : {c.GetType().BaseType!.Name} · enviados hasta ahora: {c.Enviados}");

        Ui.Paso("Polimorfismo: un subtotal de $3,000 y cada TipoCliente responde distinto");
        var tipos = (await catalogo.TiposClienteAsync(ct)).ToDictionary(t => t.TipoClienteId);
        // LINQ: agrupar por tipo, ordenar por tipo y quedarse con el primer cliente de cada grupo.
        var unoPorTipo = (await catalogo.ClientesAsync(ct))
            .GroupBy(c => c.TipoClienteId).OrderBy(g => g.Key).Select(g => g.First());
        foreach (var cliente in unoPorTipo)
        {
            // El MISMO mensaje (Calcular) a reglas distintas: cada una responde a su manera.
            var regla = descuentos.ReglaPara(cliente.TipoClienteId);
            Ui.Info($"{cliente.NombreCompleto,-20} {tipos[cliente.TipoClienteId].NombreTipo,-12} {regla.Descripcion,-32} −{Ui.Dinero(regla.Calcular(3000m))}");
        }
        Ui.Nota("Ningún if/switch por tipo de cliente: cada IReglaDescuento sabe calcular el suyo.");
    }
}

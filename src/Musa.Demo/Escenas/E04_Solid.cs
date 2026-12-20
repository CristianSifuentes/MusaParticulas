// Escenas/E04_Solid.cs · escena 4: los cinco principios SOLID, cada uno con una prueba sobre Musa.
using Musa.Demo.Dominio;      // Pedido y las reglas

namespace Musa.Demo.Escenas;

public sealed class E04_Solid(IEnumerable<IReglaDescuento> reglas) : IEscena
{
    public int Numero => 4;
    public string Titulo => "SOLID en Musa";
    public string Idea => "Cinco reglas para que el código cambie en un solo lugar y sin miedo.";
    public string Analogia => "Cada órgano una función (S), crecer sin operar (O), un trasplante compatible funciona igual (L), receptores específicos (I), el cuerpo depende de funciones, no de un órgano concreto (D).";
    public (string, string) Entrevista => (
        "Dame un ejemplo real de violar Liskov.",
        "Una subclase que compila pero rompe el contrato del padre: Cuadrado : Rectangulo que cambia el alto al "
        + "cambiar el ancho, o aquí una regla de descuento que devuelve más que el subtotal.");

    // Sin async hasta que haya algo que esperar (el catálogo, en el paso 12).
    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("S · Responsabilidad única: cada clase tiene UNA razón para cambiar");
        Ui.Info("Pedido               → cambian las reglas del pedido");
        Ui.Info("CalculadoraDescuentos→ cambia cómo se ELIGE la regla");
        Ui.Info("DescuentoPremium     → cambia el % Premium");
        Ui.Info("PedidosEnMemoria     → cambia dónde se guarda");
        Ui.Info("ServicioPedidos      → cambia el flujo del caso de uso");

        Ui.Paso("O · Abierto/cerrado: VIP se agregó con una clase nueva, sin tocar las anteriores");
        foreach (var r in reglas)
            Ui.Info($"tipo {r.TipoClienteId}: {r.Descripcion}");
        return Task.CompletedTask;
    }
}

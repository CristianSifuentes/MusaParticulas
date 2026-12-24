// Escenas/E16_Dinero.cs · escena 16: un monto sin moneda es media verdad.
using Musa.Demo.Dominio;     // Dinero, IFuentePaises, Pedido, Variante

namespace Musa.Demo.Escenas;

public sealed class E16_Dinero(IFuentePaises paises) : IEscena
{
    public int Numero => 16;
    public string Titulo => "Dinero con moneda: un monto sin moneda es media verdad";
    public string Idea => "Un decimal no sabe en qué moneda está. Dinero sí, y se niega a sumar monedas distintas: eso exige un tipo de cambio, no una suma.";
    public string Analogia => "Un número sin unidad es como una hormona sin receptor: llega, pero nadie sabe qué hacer con ella. 100 CLP y 100 USD no son la misma señal.";
    public (string, string) Entrevista => (
        "¿Por qué no usar decimal para el dinero?",
        "Porque decimal guarda la cantidad pero no la moneda, y el compilador te deja sumar dólares con pesos. Un value object Dinero "
        + "lleva la moneda, se niega a mezclarla (eso es un bug: lanza) y deja las reglas de negocio a la entidad (un pedido en CLP "
        + "rechaza una variante en USD con un Resultado). La conversión necesita un tipo de cambio externo que se guarda como foto de la venta.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · dónde vive dinero SIN moneda hoy");
        Ui.Info("Base Musa:  Productos.Precio, Pedidos.Total, DetallePedidos.PrecioUnitario (DECIMAL, sin columna de moneda)");
        Ui.Info("Código:     Pedido, Variante, descuentos, cargos de envío, Lealtad, Analítica y Ui (\"$\") usaban decimal");
        Ui.Info("Umbrales:   Corporativo «10 % desde 2,000», envío base 15, certificado 25, internacional 40, Lealtad «1 punto cada 100»");
        Ui.Nota("Pregunta abierta G6: ¿en qué moneda están los precios de Musa? Los CSV no lo dicen. Supuesto provisional, escrito: USD.");

        Ui.Paso("Lo que cada país usa (DatosPais de la escena 15)");
        foreach (var codigo in new[] { "AR", "CL", "EC" })
        {
            var p = await paises.ObtenerAsync(codigo, ct);
            if (p.Exito) Ui.Info($"{p.Valor!.Nombre,-10} {string.Join(", ", p.Valor.Monedas),-5} {(p.Valor.Monedas.Contains(Dinero.MonedaBase) ? "= moneda base: sin conversión" : "≠ moneda base: cobrar ahí exige tipo de cambio")}");
        }
    }
}

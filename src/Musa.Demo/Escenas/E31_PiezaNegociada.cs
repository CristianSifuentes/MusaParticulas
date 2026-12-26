// Escenas/E31_PiezaNegociada.cs · escena 31: aceptar es prometer, y no se promete lo que no se tiene.
using Musa.Demo.Aplicacion;  // ServicioPiezaNegociada, ServicioEjemplares
using Musa.Demo.Datos;       // ReservasEnMemoria, AcuerdosEnMemoria
using Musa.Demo.Dominio;     // Negociacion, Ejemplar, Pedido
using Musa.Demo.Salida;      // RelojManual

namespace Musa.Demo.Escenas;

public sealed class E31_PiezaNegociada : IEscena
{
    public int Numero => 31;
    public string Titulo => "Negociar una pieza única: aceptar es prometer, y no se promete lo que no se tiene";
    public string Idea => "Negociar no aparta la obra: sigue a la venta. Aceptar sí la aparta, y por eso primero se aparta y después se acepta. Si ya no está, no hay trato.";
    public string Analogia => "Dos señales compiten por el mismo receptor: la célula no responde a la que «casi» se unió. Primero la unión, después la respuesta.";
    public (string, string) Entrevista => (
        "En tu marketplace se puede hacer una oferta por una obra única. ¿Qué pasa si alguien la compra a precio de lista mientras negocian?",
        "Que gana quien la aparte primero, con la misma operación atómica de siempre. Negociar no bloquea la obra (sería regalarle "
        + "48 horas de exclusividad a cualquiera que ofrezca poco). Aceptar sí: el caso de uso aparta la obra ANTES de aceptar; si ya "
        + "no está, no acepta y la negociación sigue abierta. Si la célula no acepta, suelta la obra. El acuerdo y la reserva vencen "
        + "juntos: si no paga en 24 horas, vuelve a la venta.");

    // EJEMPLOS (no son datos de Musa): dos originales únicos.
    private static readonly Variante Acuarela = new(1006, 2, "PINT-002-ORIG", "Acuarela Puerto de Valparaíso",
        new Dictionary<string, string> { ["edición"] = "original" }, 389.99m, 1, PorEjemplar: true);
    private static readonly Variante Oleo = new(1007, 1, "PINT-001-ORIG", "Óleo Atardecer en los Andes",
        new Dictionary<string, string> { ["edición"] = "original" }, 1250m, 1, PorEjemplar: true);

    // Sin async hasta el paso 18: un método async sin ningún await es la advertencia CS1998.
    public Task EjecutarAsync(CancellationToken ct)
    {
        // Registros y servicios PROPIOS de la escena, con un reloj fijo: la salida no depende del día.
        var ahora = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

        Ui.Paso("Auditoría · lo que la escena 23 dejó escrito");
        Ui.Info("Negociacion no sabe si la obra sigue libre (y no debe: no es asunto suyo).");
        Ui.Info("Pedido.AgregarAcordado rechaza lo que se vende por ejemplar: el precio acordado y la reserva no se juntaban.");
        Ui.Nota("Dos salidas malas: bloquear la obra al abrir la negociación (48 h de exclusividad por una oferta baja) o no bloquearla nunca (aceptar algo ya vendido).");

        Ui.Paso("1 · Se negocia, y mientras tanto la obra sigue a la venta");
        var n = Negociar(41, 8, Acuarela, piso: 330m, ahora, (300m, 360m, 345m));
        Ui.Info($"Cliente 8 ofrece $300 → la galería contraoferta $360 → el cliente sube a $345 · negociación {n.Estado}, la acuarela sin apartar");
        return Task.CompletedTask;
    }

    // Una tupla con nombres como parámetro: los tres montos de la conversación, en orden.
    private static Negociacion Negociar(int id, int clienteId, Variante variante, decimal piso, DateTimeOffset ahora, (decimal Oferta, decimal Contra, decimal Final) pasos)
    {
        var n = Negociacion.Abrir(id, clienteId, variante, Dinero.EnBase(piso), ahora, TimeSpan.FromHours(48)).Valor!;
        n.Ofertar(Dinero.EnBase(pasos.Oferta), ahora);
        n.Contraofertar(Dinero.EnBase(pasos.Contra), ahora);
        n.Ofertar(Dinero.EnBase(pasos.Final), ahora);
        return n;
    }
}

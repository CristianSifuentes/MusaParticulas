// Dominio/Negociacion.cs · una célula nueva: una conversación con reglas que termina (o no) en un acuerdo de precio.
namespace Musa.Demo.Dominio;

// Escena 23 · "Prix négociés" (Artsper). Una negociación es una CÉLULA nueva, con su propia membrana, como Pedido:
// nadie escribe su estado; solo se le envían mensajes (Ofertar, Contraofertar, Aceptar, Rechazar) y ella decide.
// Caso más simple: comprar a precio de lista es una negociación de CERO rondas, así que nada de lo anterior cambia.

public enum EstadoNegociacion { Abierta, Aceptada, Rechazada, Cerrada }
public enum Parte { Comprador, Vendedor }

/// <summary>Lo que sale de una negociación aceptada: un precio para ESTE cliente y ESTA variante, válido hasta Vence.</summary>
// Un record posicional: inmutable y con igualdad por valor. El acuerdo es un HECHO; nadie lo edita después.
public sealed record AcuerdoDePrecio(int NegociacionId, int ClienteId, int VarianteId, Dinero Precio, DateTimeOffset Vence);

public sealed class Negociacion
{
    // El historial de la conversación: quién propuso, cuánto y cuándo. Solo se agregan filas.
    private readonly List<(Parte Parte, Dinero Monto, DateTimeOffset Momento)> _propuestas = [];

    public int NegociacionId { get; }
    public int ClienteId { get; }
    public Variante Variante { get; }
    public Dinero PrecioDeLista { get; }
    public DateTimeOffset Vence { get; }
    public int TopeDeRondas { get; }
    public EstadoNegociacion Estado { get; private set; } = EstadoNegociacion.Abierta;
    public AcuerdoDePrecio? Acuerdo { get; private set; }
    // AsReadOnly: quien lee el historial no lo puede modificar (la membrana, otra vez).
    public IReadOnlyList<(Parte Parte, Dinero Monto, DateTimeOffset Momento)> Propuestas => _propuestas.AsReadOnly();

    public static readonly TimeSpan VigenciaDelAcuerdo = TimeSpan.FromHours(24);

    // Constructor PRIVADO: la única puerta es Abrir, que valida antes de dejar nacer la célula.
    private Negociacion(int id, int clienteId, Variante variante, Dinero piso, DateTimeOffset vence, int topeDeRondas)
    {
        NegociacionId = id;
        ClienteId = clienteId;
        Variante = variante;
        PrecioDeLista = new Dinero(variante.Precio, variante.Moneda);
        Vence = vence;
        TopeDeRondas = topeDeRondas;
    }

    // Una fábrica que responde Resultado: abrir una negociación imposible es una regla de NEGOCIO, no un bug.
    public static Resultado<Negociacion> Abrir(int id, int clienteId, Variante variante, Dinero piso, DateTimeOffset ahora,
                                               TimeSpan duracion, int topeDeRondas = 3)
    {
        if (piso.Moneda != variante.Moneda)
            return Resultado<Negociacion>.Falla($"El piso está en {piso.Moneda} y la variante en {variante.Moneda}.");
        if (piso.Monto <= 0 || piso.Monto > variante.Precio)
            return Resultado<Negociacion>.Falla("El piso del vendedor tiene que estar entre 0 y el precio de lista.");
        if (topeDeRondas < 1)
            return Resultado<Negociacion>.Falla("Una negociación necesita al menos una ronda.");
        return Resultado<Negociacion>.Ok(new Negociacion(id, clienteId, variante, piso, ahora + duracion, topeDeRondas));
    }
}

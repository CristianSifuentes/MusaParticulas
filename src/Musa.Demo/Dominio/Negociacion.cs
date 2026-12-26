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
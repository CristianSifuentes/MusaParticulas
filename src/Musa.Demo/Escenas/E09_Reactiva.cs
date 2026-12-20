// Escenas/E09_Reactiva.cs · escena 9: los eventos como un flujo en el tiempo, con Rx.NET.

namespace Musa.Demo.Escenas;

// Lo que viaja por el flujo: una venta inventada a partir de un producto real.
public sealed record VentaEnVivo(int Numero, string Producto, int Cantidad, decimal Total);
// Datos/PedidosEnMemoria.cs · el adaptador de IRepositorioPedidos. El demo NUNCA escribe en la base Musa.
using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

public sealed class PedidosEnMemoria : IRepositorioPedidos
{
    private int _ultimoId = 100; // Musa ya tiene 100 pedidos: seguimos desde el 101

    // Interlocked.Increment suma 1 y devuelve el nuevo valor en UNA operación atómica:
    // dos hilos a la vez nunca reciben el mismo número. (_ultimoId++ son tres pasos: leer, sumar, escribir.)
    public int SiguienteId() => Interlocked.Increment(ref _ultimoId);
}

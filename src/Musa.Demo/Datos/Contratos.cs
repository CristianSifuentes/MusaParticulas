// Datos/Contratos.cs · los PUERTOS: lo que Musa le pide al mundo de afuera, sin saber quién le responde.
// Un puerto es una interfaz. Un ADAPTADOR es una clase que la cumple: en memoria, SQL Server, mañana una API.
using Musa.Demo.Mensajeria; // escena 27: IHormona y BandejaDeSalida
using Musa.Demo.Dominio; // los puertos hablan en el idioma del dominio: Pais, Producto, Pedido…

namespace Musa.Demo.Datos;

// Segregación de interfaces: quien solo LEE el catálogo (reportes, cotizador) no ve
// métodos para guardar pedidos, y quien guarda pedidos no carga con el catálogo.
// ✗ Interfaz gorda: IMusaTodo { ProductosAsync(); GuardarPedido(); BorrarCliente(); ... }


/// <summary>
/// Escena 29 · quién usó cada precio acordado. Como la reserva de un ejemplar (escena 18): la garantía «una sola vez, entre
/// TODOS los pedidos» no la puede dar un pedido, la da una operación atómica. En SQL: UPDATE AcuerdosDePrecio SET PedidoID = @p
/// WHERE NegociacionID = @n AND PedidoID IS NULL, y gana quien obtiene @@ROWCOUNT = 1 (liberable al cancelar, G12).
/// </summary>
public interface IRegistroAcuerdos
{
    /// <summary>Atómico: entre muchos pedidos a la vez, uno solo obtiene true. Un acuerdo ya usado, aunque sea por el mismo pedido, da false.</summary>
    bool IntentarUsar(int negociacionId, int pedidoId);
    void Liberar(int negociacionId, int pedidoId);
    // int? : null si nadie lo usa.
    int? UsadoPor(int negociacionId);
}

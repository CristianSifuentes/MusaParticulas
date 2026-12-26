// Aplicacion/ServicioAcuerdos.cs · el caso de uso «comprar a precio acordado»: tomar el acuerdo, y soltarlo si no se usa.
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Escena 29 · caso de uso «comprar a precio acordado». Orquesta dos garantías, igual que ServicioEjemplares:
///   - que el acuerdo no se haya usado en NINGÚN otro pedido: el registro, atómico;
///   - que ESTE pedido lo acepte (cliente, variante, vigencia, moneda): la membrana del Pedido.
/// Si el pedido lo rechaza después de tomarlo, se libera (compensación): un acuerdo nunca queda tomado por nadie.
/// </summary>
public sealed class ServicioAcuerdos(IRegistroAcuerdos registro)
{
    public Resultado Usar(Pedido pedido, Variante variante, AcuerdoDePrecio acuerdo, DateTimeOffset ahora)
    {
        // Primero TOMAR (atómico), después pedirle a la célula que lo acepte. Al revés, dos pedidos podrían aceptarlo a la vez.
        if (!registro.IntentarUsar(acuerdo.NegociacionId, pedido.PedidoId))
            return Resultado.Falla($"Ese precio acordado ya se usó en el pedido #{registro.UsadoPor(acuerdo.NegociacionId)}: vale para una compra.");

        var r = pedido.AgregarAcordado(variante, acuerdo, ahora);
        if (!r.Exito) registro.Liberar(acuerdo.NegociacionId, pedido.PedidoId); // compensación
        return r;
    }
}

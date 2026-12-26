// Escenas/E25_EstadoPorSubPedido.cs · escena 25: cada vendedor despacha lo suyo y «Enviado» sigue significando «salió todo».
using Musa.Demo.Aplicacion;     // ServicioPedidos
using Musa.Demo.Datos;          // los puertos y PedidosEnMemoria
using Musa.Demo.Dominio;        // Pedido, Variante, Vendedor, CalculadoraDescuentos
using Musa.Demo.Liquidaciones;  // Liquidacion
using Musa.Demo.Mensajeria;     // BusEnMemoria, BandejaDeEntrada, las hormonas

namespace Musa.Demo.Escenas;

public sealed class E25_EstadoPorSubPedido(ILectorVariantes variantes) : IEscena
{
    public int Numero => 25;
    public string Titulo => "Estado por sub-pedido: cada vendedor despacha lo suyo (R17)";
    public string Idea => "En una plataforma un pedido sale en varios paquetes. El estado baja al sub-pedido y el del pedido pasa a ser la suma: «Enviado» sigue significando «salió todo».";
    public string Analogia => "Un organismo multicelular: cada órgano tiene su ritmo, pero «el organismo duerme» solo cuando todos lo hacen. Nadie redefine qué es dormir.";
    public (string, string) Entrevista => (
        "Tu marketplace tiene pedidos con productos de varios vendedores. ¿Dónde vive el estado de envío?",
        "En el sub-pedido de cada vendedor. El estado del pedido se deriva: pasa a Enviado cuando salió la última parte, así que quien "
        + "ya escuchaba ese evento no cambia. Para lo parcial publico un evento NUEVO (SubPedidoEnviado) en vez de cambiar el significado "
        + "del viejo. Y lo que destraba: al vendedor se le liquida cuando sale su parte, no cuando sale la de los demás.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · el estado es del pedido entero");
        Ui.Info("Código:  Pedido.Estado (EnProceso → Enviado → Completado) · Liquidacion.Proponer exige el pedido Enviado");
        Ui.Info("Base:    Pedidos.Estado, una columna por pedido");
        Ui.Nota("Si la galería despacha el lunes y Musa el viernes, hoy la galería no cobra hasta el viernes: R17.");

        Ui.Paso("Caso más simple: un solo vendedor");
        var deSiempre = Pedido.EnLinea(925, 8, DateTime.Now);
        deSiempre.AgregarLinea((await variantes.VariantesAsync(ct)).First(v => v.VarianteId == 22), 1);
        deSiempre.EnviarSubPedido(Vendedor.MusaId);
        Ui.Ok($"Enviar la parte de Musa → el pedido #{deSiempre.PedidoId} queda {deSiempre.Estado}: lo mismo que Enviar()");
    }
}

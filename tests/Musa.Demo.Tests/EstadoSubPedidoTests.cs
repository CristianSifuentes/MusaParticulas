// tests/Musa.Demo.Tests/EstadoSubPedidoTests.cs · primero cómo se envía HOY un pedido entero; después, cada vendedor lo suyo.
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Liquidaciones;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Escena 25 · R17, estado por sub-pedido. Primero la CARACTERIZACIÓN: cómo se envía hoy un pedido entero.
/// Estas pruebas se escribieron antes del cambio y no deben ponerse rojas después de él.
/// </summary>
public class EstadoSubPedidoTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);
    private static readonly Variante Enmarcada = new(1004, 33, "GRAB-001-GCA", "Xilografía Selva", Variante.SinAtributos, 189.99m, 3, VendedorId: 2);
    private static readonly Variante Bloc = new(22, 22, "MAT-003", "Bloc de Acuarela 300 g", Variante.SinAtributos, 22.99m, 180);

    // El pedido de prueba de toda la parte: 2 blocs de Musa y la xilografía de la galería. Dos sub-pedidos.
    private static Pedido Mixto(int id = 930)
    {
        var p = Pedido.EnLinea(id, 8, Fecha);
        p.AgregarLinea(Bloc, 2);
        p.AgregarLinea(Enmarcada, 1);
        return p;
    }

    // ── Caracterización: el pedido se envía entero ────────────────────────────────────

    [Fact]
    public void Enviar_un_pedido_mixto_cambia_el_estado_una_sola_vez()
    {
        var p = Mixto();
        var cambios = new List<(EstadoPedido, EstadoPedido)>();
        p.EstadoCambiado += (_, e) => cambios.Add((e.Anterior, e.Nuevo));

        Assert.True(p.Enviar().Exito);

        Assert.Equal(EstadoPedido.Enviado, p.Estado);
        Assert.Equal([(EstadoPedido.EnProceso, EstadoPedido.Enviado)], cambios);
        Assert.Equal("El pedido ya está Enviado: no acepta más líneas.", p.AgregarLinea(Bloc, 1).Error);
    }

    [Fact]
    public void Un_pedido_sin_enviar_se_cancela_y_uno_completado_no()
    {
        var sinEnviar = Mixto(931);
        Assert.True(sinEnviar.Cancelar().Exito);

        var completado = Mixto(932);
        completado.Enviar();
        completado.Completar();
        Assert.False(completado.Cancelar().Exito);
    }
}

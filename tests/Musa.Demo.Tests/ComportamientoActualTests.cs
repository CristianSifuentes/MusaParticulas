// tests/Musa.Demo.Tests/ComportamientoActualTests.cs · la red de seguridad: lo que el demo YA hace, fijado antes de cambiarlo.
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud del comportamiento ACTUAL (pruebas de caracterización).
/// Se escribieron ANTES de introducir Variante y fijan lo que el demo ya hacía:
/// si alguna se pone roja después de un cambio, el cambio rompió algo que ya funcionaba.
/// Los números salen de la salida real de las escenas, no de cálculos hechos aquí.
/// </summary>
public class ComportamientoActualTests
{
    // Latencia cero: el catálogo en memoria responde al instante en las pruebas.
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    // Una fecha fija: una prueba que depende de DateTime.Now no se puede repetir.
    private static readonly DateTime Fecha = new(2026, 12, 19);

    private static async Task<Producto> ProductoAsync(int id) =>
        (await Catalogo.ProductosAsync()).Single(p => p.ProductoId == id);

    // [Fact]: una prueba sin parámetros. El nombre dice QUÉ se espera, en el idioma del negocio.
    [Fact] // Escena 1: la membrana rechaza los mensajes que rompen las reglas
    public async Task Pedido_rechaza_mensajes_invalidos()
    {
        var pedido = new Pedido(901, 1, 1, 1, Fecha);

        Assert.True(pedido.AgregarLinea(await ProductoAsync(1), 1).Exito);
        Assert.False(pedido.AgregarLinea(await ProductoAsync(22), -2).Exito);
        Assert.True(pedido.Enviar().Exito);
        Assert.False(pedido.AgregarLinea(await ProductoAsync(33), 1).Exito);
        Assert.True(pedido.Completar().Exito);
        Assert.False(pedido.Cancelar().Exito);
    }

    [Fact] // Escena 2: dos blocs de acuarela
    public async Task Dos_blocs_suman_lo_mismo_que_en_la_escena_2()
    {
        var pedido = new Pedido(902, 8, 4, 4, Fecha);
        pedido.AgregarLinea(await ProductoAsync(22), 2);

        Assert.Equal(45.98m, pedido.Subtotal); // el número que imprime la escena 2, no uno calculado aquí
    }

    [Fact] // Escena 1: la misma pieza dos veces es UNA línea con más cantidad
    public async Task Agregar_la_misma_pieza_dos_veces_acumula_cantidad()
    {
        var pedido = new Pedido(903, 1, 1, 1, Fecha);
        var bloc = await ProductoAsync(22);
        pedido.AgregarLinea(bloc, 1);
        pedido.AgregarLinea(bloc, 3);

        // Assert.Single: comprueba que hay exactamente un elemento y lo devuelve.
        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(4, linea.Cantidad);
        Assert.Equal(bloc.Precio, linea.PrecioUnitario);
    }

    // [Theory] + [InlineData]: la MISMA prueba con varios datos; cada InlineData es un caso.
    [Theory] // Escena 4 · Liskov: toda regla registrada cumple 0 ≤ descuento ≤ subtotal
    [InlineData(0)]
    [InlineData(45.98)]
    [InlineData(1999.99)]
    [InlineData(2000)]
    [InlineData(3000)]
    public void Toda_regla_de_descuento_respeta_su_contrato(decimal subtotal)
    {
        IReglaDescuento[] reglas = [new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()];

        Assert.All(reglas, r => Assert.InRange(r.Calcular(subtotal), 0m, subtotal));
    }

    [Fact] // Escena 4: la promo mal hecha compila, pero la célula la rechaza
    public async Task La_promo_que_viola_Liskov_es_rechazada_por_el_pedido()
    {
        var pedido = new Pedido(904, 1, 1, 1, Fecha);
        pedido.AgregarLinea(await ProductoAsync(12), 1); // Piedra Pachamama $249.99

        Assert.False(pedido.AplicarDescuento(new PromoMalHecha().Calcular(pedido.Subtotal)).Exito);
    }

    [Fact] // Escena 8: el caso de uso completo, con descuento Premium
    public async Task Crear_pedido_da_el_mismo_total_que_la_escena_8()
    {
        var servicio = new ServicioPedidos(Catalogo, new PedidosEnMemoria(),
            new CalculadoraDescuentos([new DescuentoRegular(), new DescuentoPremium(), new DescuentoCorporativo(), new DescuentoVip()]),
            new BusEnMemoria(), new GeografiaEnMemoria(), TimeProvider.System);

        var r = await servicio.CrearAsync(new SolicitudPedido(6, 5, 5, [(2, 2), (33, 1)]));

        Assert.True(r.Exito, r.Error); // el segundo argumento es el mensaje si falla: el «no, porque…» de la célula
        Assert.Equal(201, r.Valor!.PedidoId);
        Assert.Equal(919.97m, r.Valor.Subtotal);
        Assert.Equal(873.97m, r.Valor.Total);
    }
}

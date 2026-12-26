// tests/Musa.Demo.Tests/PedidoEnLineaTests.cs · pedidos sin sucursal ni empleado, y reportes que no los pierden.
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 21 (R16). Sin caracterización nueva: las 91 anteriores crean pedidos con
/// sucursal y empleado y siguen en verde sin cambios, que es justo lo que había que conservar.
/// </summary>
public class PedidoEnLineaTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);

    [Fact]
    public void El_pedido_de_siempre_es_de_mostrador()
    {
        var p = new Pedido(901, 8, 4, 4, Fecha);

        Assert.True(p.EsDeMostrador);
        // Comparar dos valores de una vez con una tupla: (4, 4) contra (int?, int?).
        Assert.Equal((4, 4), (p.SucursalId, p.EmpleadoId));
    }

    [Fact]
    public void Un_pedido_en_linea_no_tiene_sucursal_ni_empleado()
    {
        var p = Pedido.EnLinea(902, 8, Fecha);

        Assert.False(p.EsDeMostrador);
        Assert.Null(p.SucursalId);
        Assert.Null(p.EmpleadoId);
    }

    // [Theory] + [InlineData]: la misma prueba con varios datos. Cada InlineData cuenta como una prueba.
    [Theory] // El CHECK en código: los dos o ninguno
    [InlineData(4, null)]
    [InlineData(null, 4)]
    public void Sucursal_y_empleado_van_juntos(int? sucursal, int? empleado) =>
        Assert.Throws<ArgumentException>(() => new Pedido(903, 8, sucursal, empleado, Fecha));
}

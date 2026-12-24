// tests/Musa.Demo.Tests/DineroTests.cs · nunca se suman monedas distintas.
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>Funciones de aptitud de la escena 16 (cierra R7): nunca se suman monedas distintas.</summary>
[Collection(nameof(ConsolaCompartida))]
public class DineroTests
{
    private static readonly DateTime Fecha = new(2026, 12, 19);

    [Fact]
    public void Misma_moneda_se_suma_resta_y_multiplica()
    {
        var a = new Dinero(100m, "CLP");

        // Assert.Equal con records: compara monto Y moneda.
        Assert.Equal(new Dinero(150m, "CLP"), a + new Dinero(50m, "CLP"));
        Assert.Equal(new Dinero(60m, "CLP"), a - new Dinero(40m, "CLP"));
        Assert.Equal(new Dinero(105m, "CLP"), a * 1.05m);
    }

    [Fact] // Mezclar monedas es un error de programación: lanza, no se disimula
    public void Sumar_monedas_distintas_lanza()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Dinero.EnBase(10m) + new Dinero(10m, "CLP"));
        Assert.Contains("sin un tipo de cambio", ex.Message);
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("US")]
    [InlineData("DOLAR")]
    [InlineData("")]
    public void La_moneda_es_un_codigo_ISO_de_tres_letras(string moneda) =>
        Assert.Throws<ArgumentException>(() => new Dinero(1m, moneda));

    [Fact]
    public void Se_lee_con_su_moneda()
    {
        Assert.Equal("140,000.00 CLP", new Dinero(140000m, "CLP").ToString());
        Assert.Equal("$873.97", Ui.Dinero(Dinero.EnBase(873.97m))); // la base se sigue viendo como siempre
        Assert.Equal("140,000.00 CLP", Ui.Dinero(new Dinero(140000m, "CLP")));
    }
}

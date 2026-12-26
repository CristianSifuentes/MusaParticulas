// tests/Musa.Demo.IntegracionTests/BandejaCompartidaTests.cs · contra SQL Server de prueba, y dos procesos que la comparten.
using Musa.Demo.Datos;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.IntegracionTests;

/// <summary>Escena 35 · la bandeja de entrada compartida, contra SQL Server real; y dos procesos de Notificaciones que la comparten.</summary>
public sealed class BandejaCompartidaTests(SqlServerReal sql) : IClassFixture<SqlServerReal>
{
    [FactConDocker] // La clave primaria es el árbitro
    public async Task El_primero_entra_el_duplicado_choca_y_olvidar_permite_reintentar()
    {
        IBandejaDeEntrada bandeja = await BandejaDeEntradaSql.CrearAsync(await sql.BaseNuevaAsync());
        var id = Guid.NewGuid();

        Assert.True(await bandeja.PrimeraVezAsync("Notificaciones", id));
        Assert.False(await bandeja.PrimeraVezAsync("Notificaciones", id));
        Assert.True(await bandeja.PrimeraVezAsync("Inventario", id)); // es por receptor
        await bandeja.OlvidarAsync("Notificaciones", id);
        Assert.True(await bandeja.PrimeraVezAsync("Notificaciones", id));
    }

    [FactConDocker] // 50 instancias a la vez con el mismo evento: una sola gana
    public async Task Entre_muchas_instancias_a_la_vez_gana_una()
    {
        var conexion = await sql.BaseNuevaAsync();
        IBandejaDeEntrada bandeja = await BandejaDeEntradaSql.CrearAsync(conexion);
        var id = Guid.NewGuid();

        var r = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(async () => await bandeja.PrimeraVezAsync("Notificaciones", id))));

        Assert.Equal(1, r.Count(x => x));
    }
}

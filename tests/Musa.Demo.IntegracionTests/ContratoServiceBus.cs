// tests/Musa.Demo.IntegracionTests/ContratoServiceBus.cs · el MISMO contrato del bus, contra el emulador de Azure Service Bus.
using Musa.Plataforma.ServiceBus;

namespace Musa.Demo.IntegracionTests;

/// <summary>Escena 40 · el MISMO contrato del bus, ahora contra el emulador de Azure Service Bus. Cada prueba usa su propio tópico.</summary>
// IClassFixture: un emulador para toda la clase (arrancarlo tarda). IAsyncLifetime: cerrar los buses al terminar.
public sealed class ContratoServiceBus(ServiceBusEmulador emulador) : ContratoDelBus, IClassFixture<ServiceBusEmulador>, IAsyncLifetime
{
    private readonly List<BusServiceBus> _buses = [];

    // La bandeja y la política llegan al bus cuando el bus sabe usarlas (pasos 6 y 7).
    protected override async Task<IBusDeEventos> CrearAsync(BandejaDeEntrada bandeja, PoliticaDeReintentos politica)
    {
        var bus = await BusServiceBus.ConectarAsync(emulador.Conexion, emulador.ConexionAdministracion, bandeja, politica,
                                                    prefijo: $"p{Guid.NewGuid():N}"[..12]);
        _buses.Add(bus);
        return bus;
    }

    // Todavía no sabe contar sus muertos: llega en el paso 9, con MuertosEnColaAsync.
    protected override Task<int> MuertosAsync(IBusDeEventos bus) => Task.FromResult(0);

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() { foreach (var b in _buses) await b.DisposeAsync(); }

    [FactConDocker] public Task Sobre() => El_sobre_llega_entero();
    [FactConDocker] public Task Abanico() => Cada_receptor_recibe_su_copia();
    [FactConDocker] public Task Duplicado() => Un_duplicado_no_produce_un_segundo_efecto();
    [FactConDocker] public Task Pasajero() => Lo_pasajero_se_reintenta_y_no_muere();
}

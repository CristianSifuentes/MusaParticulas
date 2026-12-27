// src/Musa.Plataforma.ServiceBus/BusServiceBus.cs · el mismo bus, sobre un broker GESTIONADO: Azure Service Bus.
using Azure.Messaging.ServiceBus;                // ServiceBusClient, ServiceBusSender, ServiceBusProcessor, ServiceBusMessage
using Azure.Messaging.ServiceBus.Administration; // crear tópicos y suscripciones
using Musa.Contratos;                            // IHormona y ContratoHormonas (el cuerpo v1)

namespace Musa.Plataforma.ServiceBus;

/// <summary>
/// Escena 40 · DC24, el broker GESTIONADO: el mismo IBusDeEventos sobre Azure Service Bus. Sirve igual para el emulador local
/// (Docker) y para Azure real: lo único que cambia es la cadena de conexión, que nunca va en el código (variable de entorno o
/// dotnet user-secrets).
///
/// Cómo se traducen las decisiones ya tomadas (y qué trae el servicio de serie que en RabbitMQ hubo que construir):
///   - DC25 · el cuerpo es ContratoHormonas v1; MessageId = EventoId; ApplicationProperties: musa-tipo y musa-version.
/// </summary>
// Paso 2: todavía no es un IBusDeEventos (no sabe suscribir). Lo será en el paso 3.
public sealed class BusServiceBus : IAsyncDisposable
{
    // Un cliente por bus (abre UNA conexión AMQP) y un emisor para el tópico. Los dos se reusan: crearlos es caro.
    private readonly ServiceBusClient _cliente;
    private readonly ServiceBusSender _emisor;

    public string Topico { get; }

    // Privado: el bus solo se obtiene con ConectarAsync, que deja el tópico creado.
    private BusServiceBus(ServiceBusClient cliente, string topico)
    {
        // Asignación por tuplas: varios campos en una línea.
        (_cliente, Topico) = (cliente, topico);
        _emisor = cliente.CreateSender(topico);
    }

    /// <param name="conexion">La de mensajería (AMQP). En el emulador: la cadena pública de desarrollo; en Azure, la del namespace.</param>
    /// <param name="conexionAdministracion">La que permite crear tópicos y suscripciones. En el emulador lleva el puerto 5300; en Azure suele ser la misma.</param>
    public static async Task<BusServiceBus> ConectarAsync(string conexion, string conexionAdministracion, string prefijo = "musa", CancellationToken ct = default)
    {
        // Administrar (crear entidades) y mensajear son dos clientes distintos: en el emulador, hasta dos puertos distintos.
        var admin = new ServiceBusAdministrationClient(conexionAdministracion);
        var topico = $"{prefijo}.hormonas";
        if (!await admin.TopicExistsAsync(topico, ct))
            await admin.CreateTopicAsync(topico, ct);
        return new BusServiceBus(new ServiceBusClient(conexion), topico);
    }

    public async ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        var tipo = evento.GetType();
        var hormona = evento as IHormona ?? throw new ArgumentException($"{tipo.Name} no es una hormona: no viaja por el broker.", nameof(evento));
        // El sobre (DC25): el cuerpo es el contrato v1; el EventoId viaja como MessageId; Subject lleva el tipo para filtrar.
        var mensaje = new ServiceBusMessage(ContratoHormonas.Escribir(hormona))
        {
            MessageId = hormona.EventoId.ToString(),
            Subject = tipo.Name, // el filtro de cada suscripción
            ContentType = "application/json",
            ApplicationProperties = { ["musa-tipo"] = ContratoHormonas.NombreDe(tipo), ["musa-version"] = ContratoHormonas.Version },
        };
        await _emisor.SendMessageAsync(mensaje, ct); // vuelve cuando el servicio lo aceptó
    }

    public async ValueTask DisposeAsync()
    {
        await _emisor.DisposeAsync();
        await _cliente.DisposeAsync();
    }
}

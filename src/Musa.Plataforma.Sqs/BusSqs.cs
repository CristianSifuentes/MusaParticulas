// src/Musa.Plataforma.Sqs/BusSqs.cs · el mismo bus sobre Amazon SQS: una cola por receptor, y SNS (si lo hay) para el abanico.
using System.Collections.Concurrent;
using System.Text;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using Musa.Contratos;
// Los dos SDK tienen un MessageAttributeValue: el alias dice cuál es el de SQS.
using MessageAttributeValue = Amazon.SQS.Model.MessageAttributeValue;

namespace Musa.Plataforma.Sqs;

/// <summary>
/// Escena 41 · el mismo IBusDeEventos sobre Amazon SQS. Una cola por receptor y tipo «{prefijo}-{receptor}-{tipo}», con su
/// cola de muertos «…-muertos». Dos maneras de repartir (el abanico):
///   - CON SNS (AWS real, LocalStack): un tópico «{prefijo}-hormonas»; cada cola se suscribe con una política de filtro por
///     el atributo «musa-tipo-clr» y entrega cruda. Quien publica no conoce las colas.
///   - SIN SNS (ElasticMQ, que solo emula SQS): quien publica busca las colas «{prefijo}-*-{tipo}» por su NOMBRE y manda una
///     copia a cada una. Es una diferencia real con AWS, escrita: el publicador depende de una convención de nombres.
/// </summary>
// Paso 3: todavía no es un IBusDeEventos (no sabe suscribir). Lo será en el paso 4.
public sealed class BusSqs
{
    // El atributo que filtra: el nombre del tipo .NET, como en el Subject de Service Bus.
    private const string AtributoTipo = "musa-tipo-clr";
    private readonly IAmazonSQS _sqs;
    private readonly IAmazonSimpleNotificationService? _sns;
    private readonly string? _topicoArn;
    private readonly string _prefijo;
    private readonly ConcurrentDictionary<Type, int> _receptoresPorTipo = new();
    private int _pendientes;

    private BusSqs(IAmazonSQS sqs, IAmazonSimpleNotificationService? sns, string? topicoArn, string prefijo)
    {
        (_sqs, _sns, _topicoArn, _prefijo) = (sqs, sns, topicoArn, prefijo);
    }

    public bool ConSns => _sns is not null;

    /// <param name="sns">null = sin SNS (ElasticMQ): el abanico se arma por nombre de cola.</param>
    public static async Task<BusSqs> ConectarAsync(IAmazonSQS sqs, IAmazonSimpleNotificationService? sns,
                                                   string prefijo = "musa", CancellationToken ct = default)
    {
        string? topicoArn = null;
        if (sns is not null)
            topicoArn = (await sns.CreateTopicAsync($"{prefijo}-hormonas", ct)).TopicArn; // idempotente: si existe, devuelve el mismo
        return new BusSqs(sqs, sns, topicoArn, prefijo);
    }

    // El sobre (DC25) va en los atributos del mensaje: el cuerpo es el contrato v1, igual que en los otros brokers.
    public async ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        var tipo = evento.GetType();
        var hormona = evento as IHormona ?? throw new ArgumentException($"{tipo.Name} no es una hormona: no viaja por el broker.", nameof(evento));
        var cuerpo = Encoding.UTF8.GetString(ContratoHormonas.Escribir(hormona));
        Interlocked.Add(ref _pendientes, _receptoresPorTipo.GetValueOrDefault(tipo));
        try
        {
            if (_sns is not null)
                await _sns.PublishAsync(new PublishRequest
                {
                    TopicArn = _topicoArn, Message = cuerpo,
                    MessageAttributes = new Dictionary<string, Amazon.SimpleNotificationService.Model.MessageAttributeValue>
                    {
                        [AtributoTipo] = new() { DataType = "String", StringValue = tipo.Name },
                        ["musa-tipo"] = new() { DataType = "String", StringValue = ContratoHormonas.NombreDe(tipo) },
                        ["musa-version"] = new() { DataType = "Number", StringValue = ContratoHormonas.Version.ToString() },
                        ["musa-evento-id"] = new() { DataType = "String", StringValue = hormona.EventoId.ToString() },
                    },
                }, ct);
            else
                foreach (var cola in await ColasDeAsync(tipo.Name, ct)) // sin SNS: el abanico por nombre
                    await _sqs.SendMessageAsync(new SendMessageRequest
                    {
                        QueueUrl = cola, MessageBody = cuerpo,
                        MessageAttributes = new Dictionary<string, MessageAttributeValue>
                        {
                            [AtributoTipo] = new() { DataType = "String", StringValue = tipo.Name },
                            ["musa-tipo"] = new() { DataType = "String", StringValue = ContratoHormonas.NombreDe(tipo) },
                            ["musa-version"] = new() { DataType = "Number", StringValue = ContratoHormonas.Version.ToString() },
                            ["musa-evento-id"] = new() { DataType = "String", StringValue = hormona.EventoId.ToString() },
                        },
                    }, ct);
        }
        catch
        {
            Interlocked.Add(ref _pendientes, -_receptoresPorTipo.GetValueOrDefault(tipo));
            throw;
        }
    }

    // Sin SNS, el publicador tiene que conocer las colas: las busca por prefijo y se queda con las de este tipo.
    private async Task<IEnumerable<string>> ColasDeAsync(string tipo, CancellationToken ct) =>
        ((await _sqs.ListQueuesAsync(new ListQueuesRequest { QueueNamePrefix = $"{_prefijo}-" }, ct)).QueueUrls ?? [])
            .Where(u => u.EndsWith($"-{tipo}", StringComparison.Ordinal));

    public async Task EsperarInactivoAsync(CancellationToken ct = default)
    {
        while (Volatile.Read(ref _pendientes) > 0)
            await Task.Delay(20, ct);
    }
}

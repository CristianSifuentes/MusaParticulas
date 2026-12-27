// src/Musa.Plataforma.Sqs/BusSqs.cs · el mismo bus sobre Amazon SQS: una cola por receptor, y SNS (si lo hay) para el abanico.
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using Musa.Contratos;
using Musa.Plataforma;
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
/// Reintentos: SQS cuenta las recepciones (ApproximateReceiveCount); al fallar se cambia la visibilidad para reintentar con
/// espera, y al rendirse (o con una FallaPermanente) se copia a la cola de muertos y se borra. Colas estándar: el orden es
/// «lo mejor posible», no garantizado (para orden estricto, colas FIFO).
/// </summary>
public sealed class BusSqs : IBusDeEventos, IAsyncDisposable
{
    // El atributo que filtra: el nombre del tipo .NET, como en el Subject de Service Bus.
    private const string AtributoTipo = "musa-tipo-clr";
    private readonly IAmazonSQS _sqs;
    private readonly IAmazonSimpleNotificationService? _sns;
    private readonly string? _topicoArn;
    private readonly IBandejaDeEntrada? _bandeja;
    private readonly PoliticaDeReintentos _politica;
    private readonly string _prefijo;
    private readonly ConcurrentDictionary<Type, int> _receptoresPorTipo = new();
    private readonly List<string> _colasDeMuertos = [];
    private readonly List<string> _colas = [];          // todo lo que este bus creó, para poder borrarlo (AWS cobra)
    private readonly List<string> _suscripcionesSns = [];
    // SQS no empuja: cada receptor tiene un bucle que pregunta. _apagar los detiene al cerrar el bus.
    private readonly CancellationTokenSource _apagar = new();
    private readonly List<Task> _bucles = [];
    private int _pendientes;

    private BusSqs(IAmazonSQS sqs, IAmazonSimpleNotificationService? sns, string? topicoArn, IBandejaDeEntrada? bandeja,
                   PoliticaDeReintentos politica, string prefijo)
    {
        (_sqs, _sns, _topicoArn, _bandeja, _politica, _prefijo) = (sqs, sns, topicoArn, bandeja, politica, prefijo);
    }

    public bool ConSns => _sns is not null;

    /// <param name="sns">null = sin SNS (ElasticMQ): el abanico se arma por nombre de cola.</param>
    public static async Task<BusSqs> ConectarAsync(IAmazonSQS sqs, IAmazonSimpleNotificationService? sns, IBandejaDeEntrada? bandeja = null,
                                                   PoliticaDeReintentos? politica = null, string prefijo = "musa", CancellationToken ct = default)
    {
        string? topicoArn = null;
        if (sns is not null)
            topicoArn = (await sns.CreateTopicAsync($"{prefijo}-hormonas", ct)).TopicArn; // idempotente: si existe, devuelve el mismo
        return new BusSqs(sqs, sns, topicoArn, bandeja, politica ?? new PoliticaDeReintentos(3, TimeSpan.Zero), prefijo);
    }

    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador) =>
        SuscribirAsync(receptor, manejador).GetAwaiter().GetResult(); // la interfaz nació síncrona: se espera al arrancar

    private async Task SuscribirAsync<T>(string receptor, Func<T, CancellationToken, Task> manejador)
    {
        var tipo = typeof(T).Name;
        var nombre = $"{_prefijo}-{Limpio(receptor)}-{tipo}";
        // Crear una cola que ya existe con los mismos atributos devuelve la misma URL: idempotente.
        var cola = (await _sqs.CreateQueueAsync(nombre)).QueueUrl;
        var muertos = (await _sqs.CreateQueueAsync($"{nombre}-muertos")).QueueUrl; // nace con la cola; se usa desde el paso 8
        lock (_colasDeMuertos) { _colasDeMuertos.Add(muertos); _colas.Add(cola); _colas.Add(muertos); }

        // Con SNS: la cola se suscribe al tópico con un filtro por tipo y entrega cruda (el cuerpo llega tal cual, sin sobre de SNS).
        if (_sns is not null)
        {
            var colaArn = (await _sqs.GetQueueAttributesAsync(cola, ["QueueArn"])).Attributes["QueueArn"];
            await _sqs.SetQueueAttributesAsync(cola, new Dictionary<string, string>
            {
                // Solo el tópico de este bus puede escribir en la cola.
                ["Policy"] = JsonSerializer.Serialize(new
                {
                    Version = "2012-10-17",
                    Statement = new[]
                    {
                        new
                        {
                            Effect = "Allow", Principal = new { Service = "sns.amazonaws.com" }, Action = "sqs:SendMessage", Resource = colaArn,
                            Condition = new { ArnEquals = new Dictionary<string, string> { ["aws:SourceArn"] = _topicoArn! } },
                        },
                    },
                }),
            });
            var suscripcion = await _sns.SubscribeAsync(new SubscribeRequest
            {
                TopicArn = _topicoArn, Protocol = "sqs", Endpoint = colaArn,
                Attributes = new Dictionary<string, string>
                {
                    ["RawMessageDelivery"] = "true",
                    ["FilterPolicy"] = $$"""{"{{AtributoTipo}}":["{{tipo}}"]}""",
                },
            });
            lock (_colasDeMuertos) _suscripcionesSns.Add(suscripcion.SubscriptionArn);
        }
        _receptoresPorTipo.AddOrUpdate(typeof(T), 1, (_, n) => n + 1);
        lock (_bucles) _bucles.Add(Task.Run(() => AtenderAsync(receptor, tipo, cola, muertos, manejador)));
    }

    // Long polling: WaitTimeSeconds = 1 espera hasta un segundo a que llegue algo, en vez de preguntar sin parar.
    private async Task AtenderAsync<T>(string receptor, string tipo, string cola, string muertos, Func<T, CancellationToken, Task> manejador)
    {
        var ct = _apagar.Token;
        while (!ct.IsCancellationRequested)
        {
            ReceiveMessageResponse respuesta;
            try
            {
                respuesta = await _sqs.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl = cola, MaxNumberOfMessages = 1, WaitTimeSeconds = 1,
                    MessageAttributeNames = ["All"], MessageSystemAttributeNames = ["ApproximateReceiveCount"],
                }, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            foreach (var m in respuesta.Messages ?? [])
                await EntregarAsync(receptor, tipo, cola, muertos, m, manejador, ct);
        }
    }

    private async Task EntregarAsync<T>(string receptor, string tipo, string cola, string muertos, Message m,
                                        Func<T, CancellationToken, Task> manejador, CancellationToken ct)
    {
        var messageId = m.MessageAttributes?.GetValueOrDefault("musa-evento-id")?.StringValue;
        T evento;
        try
        {
            evento = (T)ContratoHormonas.Leer(typeof(T), Encoding.UTF8.GetBytes(m.Body), messageId);
        }
        catch (JsonException ex)
        {
            Ui.Mal($"{receptor} no pudo leer un {tipo}: {ex.Message} → muertos");
            await AMuertosAsync(cola, muertos, m, "sobre-ilegible", ct);
            return;
        }

        // La bandeja de entrada (escena 20): SQS entrega «al menos una vez».
        var hormona = evento as IHormona;
        if (_bandeja is not null && hormona is not null && !await _bandeja.PrimeraVezAsync(receptor, hormona.EventoId, ct))
        {
            Ui.Nota($"{receptor} ignoró un duplicado de {tipo} ({hormona.EventoId.ToString()[..8]})");
            await _sqs.DeleteMessageAsync(cola, m.ReceiptHandle, ct);
            Interlocked.Decrement(ref _pendientes);
            return;
        }
        // Atender y DESPUÉS borrar: si el proceso muere en medio, el mensaje reaparece cuando vence su visibilidad.
        try
        {
            await manejador(evento, ct);
            await _sqs.DeleteMessageAsync(cola, m.ReceiptHandle, ct);
            Interlocked.Decrement(ref _pendientes);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            if (_bandeja is not null && hormona is not null) await _bandeja.OlvidarAsync(receptor, hormona.EventoId, ct);
            var intento = int.Parse(m.Attributes?.GetValueOrDefault("ApproximateReceiveCount") ?? "1"); // lo cuenta SQS
            if (!_politica.Reintenta(ex, intento))
            {
                var permanente = intento < _politica.Intentos;
                Ui.Mal($"{receptor} falló con {tipo}: {ex.Message}{(permanente ? " (permanente: sin reintentos)" : "")} → cola de muertos");
                await AMuertosAsync(cola, muertos, m, permanente ? "falla-permanente" : "sin-mas-intentos", ct);
                return;
            }
            var espera = _politica.Espera * Math.Pow(2, intento - 1);
            Ui.Nota($"{receptor} falló con {tipo} (intento {intento} de {_politica.Intentos}): {ex.Message}. Reintenta en {espera.TotalMilliseconds:0} ms");
            // SQS mide la visibilidad en segundos: una espera menor a 1 s vuelve enseguida.
            await _sqs.ChangeMessageVisibilityAsync(cola, m.ReceiptHandle, (int)Math.Ceiling(espera.TotalSeconds), ct);
        }
    }

    /// <summary>Copiar a muertos y LUEGO borrar: si el proceso cae en medio, queda duplicado en muertos, nunca perdido.</summary>
    private async Task AMuertosAsync(string cola, string muertos, Message m, string motivo, CancellationToken ct)
    {
        await _sqs.SendMessageAsync(new SendMessageRequest
        {
            QueueUrl = muertos, MessageBody = m.Body,
            MessageAttributes = new Dictionary<string, MessageAttributeValue>(m.MessageAttributes ?? [])
            {
                ["musa-motivo"] = new() { DataType = "String", StringValue = motivo },
            },
        }, ct);
        await _sqs.DeleteMessageAsync(cola, m.ReceiptHandle, ct);
        Interlocked.Decrement(ref _pendientes);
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

    // ApproximateNumberOfMessages: SQS da el número aproximado; para una prueba que espera un poco, alcanza.
    public async Task<int> MuertosEnColaAsync(CancellationToken ct = default)
    {
        string[] colas;
        lock (_colasDeMuertos) colas = [.. _colasDeMuertos];
        var total = 0;
        foreach (var c in colas)
            total += int.Parse((await _sqs.GetQueueAttributesAsync(c, ["ApproximateNumberOfMessages"], ct)).Attributes["ApproximateNumberOfMessages"]);
        return total;
    }

    /// <summary>Nombres de cola de SQS: letras, dígitos, guiones y guiones bajos.</summary>
    private static string Limpio(string receptor) =>
        new(receptor.Normalize(NormalizationForm.FormD).Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').ToArray());
    /// <summary>
    /// Escena 41 · AWS: borra lo que ESTE bus creó (suscripciones, tópico, colas y colas de muertos). Las pruebas contra AWS
    /// real lo llaman siempre al terminar, para no dejar recursos (ni costos) olvidados. Nunca toca recursos de otro prefijo.
    /// </summary>
    public async Task BorrarRecursosAsync(CancellationToken ct = default)
    {
        string[] colas, suscripciones;
        lock (_colasDeMuertos) { colas = [.. _colas]; suscripciones = [.. _suscripcionesSns]; }
        if (_sns is not null)
        {
            foreach (var s in suscripciones) await _sns.UnsubscribeAsync(s, ct);
            await _sns.DeleteTopicAsync(_topicoArn, ct);
        }
        foreach (var c in colas) await _sqs.DeleteQueueAsync(c, ct);
    }

    private int _liberado;

    /// <summary>Idempotente: llamarlo dos veces (un «await using» y una llamada explícita) no falla.</summary>

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _liberado, 1) == 1) return;
        _apagar.Cancel();
        Task[] bucles;
        lock (_bucles) bucles = [.. _bucles];
        try { await Task.WhenAll(bucles); } catch (OperationCanceledException) { }
        _apagar.Dispose();
    }
}

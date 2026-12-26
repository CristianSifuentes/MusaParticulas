// Mensajeria/Bus.cs · las HORMONAS de integración y el TORRENTE SANGUÍNEO que las lleva.
using System.Threading.Channels; // Channel: una cola asíncrona productor → consumidor, incluida en .NET
using Musa.Demo.Dominio;         // Dinero

namespace Musa.Demo.Mensajeria;

// Hormonas de integración: lo que una célula publica para quien quiera escuchar.
// record inmutable: una hormona liberada no se modifica. Su nombre va en PASADO: describe algo que YA ocurrió.
// SubdivisionEnvioId llegó con la escena 12: es opcional al final, así los receptores viejos no cambian.
// Moneda llegó con la escena 16, con la misma regla. Un evento sin moneda está en la moneda base (lector tolerante).
// EventoId llegó con la escena 20 (DC21) sin tocar ningún constructor: nace solo, viaja con el evento y un duplicado lo repite.
public sealed record PedidoCreado(int PedidoId, int ClienteId, decimal Total, int? SubdivisionEnvioId = null,
                                  string? Moneda = null) : IHormona
{
    // init: se puede fijar al crear (o en un «with»), nunca después. Guid.NewGuid(): un id único que nace con el evento.
    public Guid EventoId { get; init; } = Guid.NewGuid();
    // ?? : un evento viejo (sin moneda) se lee en la moneda base. Total sigue siendo decimal para los receptores de siempre.
    public Dinero TotalConMoneda => new(Total, Moneda ?? Dinero.MonedaBase);
}
// Lleva solo lo que un receptor necesita (qué productos y cuántos), no el Pedido entero:
// una tupla con nombres (ProductoId, Cantidad) por línea.

// Variantes llegó con la escena 14, con la misma regla: se AGREGA un campo opcional al final; Lineas no se renombra ni se quita.
// Un receptor viejo sigue leyendo Lineas (por producto); uno nuevo lee Variantes. En un bus real (JSON) agregar es
// compatible, renombrar o quitar no lo es.
public sealed record PedidoEnviado(int PedidoId, int ClienteId, IReadOnlyList<(int ProductoId, int Cantidad)> Lineas,
                                   IReadOnlyList<(int VarianteId, int Cantidad)>? Variantes = null) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
}

// Escena 25 · R17. Una hormona NUEVA en vez de cambiar el significado de la vieja: PedidoEnviado sigue diciendo
// "salió el pedido entero" y llega una sola vez; SubPedidoEnviado dice "salió la parte de este vendedor".
// Quien quiera enterarse por partes se suscribe a la nueva; nadie que ya escuchaba se entera de nada distinto.
public sealed record SubPedidoEnviado(int PedidoId, int ClienteId, int VendedorId,
                                      IReadOnlyList<(int VarianteId, int Cantidad)> Variantes) : IHormona
{
    public Guid EventoId { get; init; } = Guid.NewGuid();
}

// El contrato del torrente sanguíneo. Quien publica y quien escucha dependen de ESTO, no de un bus concreto.
public interface IBusDeEventos
{
    // Suscribir<T>: «avísame cuando circule una hormona de tipo T». El receptor es un nombre (para los errores);
    // el manejador, una función que recibe el evento y un token y devuelve Task.
    void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador);
    // ValueTask: como Task, pero sin crear un objeto cuando la operación termina al instante (casi siempre).
    // where T : notnull → no se publica un null: una hormona siempre es algo.
    ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull;
    // Para las demos y las pruebas: esperar a que no quede ninguna hormona circulando.
    Task EsperarInactivoAsync(CancellationToken ct = default);
}

/// <summary>
/// Escena 28 · R19. Cuántas veces se intenta un receptor con la MISMA entrega antes de rendirse, y cuánto se espera entre
/// intentos (se duplica cada vez). Caso más simple: un intento, que es lo que el bus hacía siempre.
/// Escena 34: EsPermanente (opcional, al final) dice qué fallas NO se reintentan: van directo a mensajes muertos.
/// Sin él, todo se reintenta como en la escena 28.
/// </summary>
public sealed record PoliticaDeReintentos(int Intentos, TimeSpan Espera, Func<Exception, bool>? EsPermanente = null)
{
    // static readonly: UNA instancia compartida con nombre. Es inmutable (un record), así que compartirla es seguro.
    public static readonly PoliticaDeReintentos UnIntento = new(1, TimeSpan.Zero);

    /// <summary>El criterio de Musa: solo lo que el receptor declaró permanente. Un timeout o un servicio caído se reintentan.</summary>
    public static bool FallaDeclaradaPermanente(Exception ex) => ex is FallaPermanente; // lista blanca: lo que no se declaró, se reintenta

    // «!= true»: sin criterio (null) nada es permanente; con criterio, solo lo que el criterio diga.
    public bool Reintenta(Exception ex, int intento) => intento < Intentos && EsPermanente?.Invoke(ex) != true;
}

/// <summary>Una hormona que un receptor no pudo procesar. Se guarda entera para que una persona la pueda reintentar.</summary>
public sealed record MensajeMuerto(string Receptor, object Evento, int Intentos, string Motivo, DateTimeOffset Momento);

/// <summary>
/// Torrente sanguíneo: una cola (Channel) en memoria. Quien publica no espera a los receptores
/// ni sabe cuántos hay. En producción esto sería RabbitMQ, Azure Service Bus, Kafka…
/// Escena 20: con una BandejaDeEntrada, cada receptor procesa cada hormona una sola vez aunque llegue repetida (R18).
/// Sin ella (null), el bus se comporta como antes: es la forma de mostrar el problema.
/// Escena 28: un receptor que falla se reintenta según la política y, si se rinde, la hormona queda en mensajes muertos
/// POR RECEPTOR (los demás ya la procesaron). Nada se pierde en silencio; una persona la reintenta cuando lo arregla.
/// </summary>
public sealed class BusEnMemoria : IBusDeEventos
{
    private readonly IBandejaDeEntrada? _bandeja;
    private readonly PoliticaDeReintentos _politica;

    // Channel<object>: cualquier hormona entra. CreateUnbounded: sin límite de tamaño (quien publica nunca espera).
    // SingleReader = true: promete que UN solo lector la vacía (el corazón, paso 6) y .NET lo aprovecha para ir más rápido.
    private readonly Channel<object> _cola = Channel.CreateUnbounded<object>(new UnboundedChannelOptions { SingleReader = true });
    // Cada receptor: su nombre, el tipo de hormona que escucha y una función que recibe object.
    // Una lista de tuplas con nombre; [] = lista vacía.
    private readonly List<(string Receptor, Type Tipo, Func<object, CancellationToken, Task> Manejar)> _receptores = [];
    private readonly List<MensajeMuerto> _muertos = []; // escena 28: lo que cada receptor no pudo procesar
    // Lock (C# 13): un candado dedicado. Varios hilos pueden suscribir a la vez; la lista no es segura sola.
    private readonly Lock _candado = new();
    // Cuántas hormonas circulan todavía. Se cambia con Interlocked (atómico): publican y bombean hilos distintos.
    private int _pendientes;

    // El corazón late desde que nace el bus: Task.Run arranca BombearAsync en otro hilo y no se espera.
    // "_ =" descarta la Task a propósito (dice «sé que no la espero»).
    // bandeja opcional: new BusEnMemoria() sigue compilando (las pruebas y escenas de siempre).
    // Escena 28: la política, opcional y AL FINAL. Sin ella, un intento: el bus de siempre (y la escena 20).
    public BusEnMemoria(IBandejaDeEntrada? bandeja = null, PoliticaDeReintentos? politica = null)
    {
        _bandeja = bandeja;
        _politica = politica ?? PoliticaDeReintentos.UnIntento;
        _ = Task.Run(BombearAsync);
    }

    // Una COPIA tomada bajo el candado: quien la recorre no ve la lista cambiar.
    public IReadOnlyList<MensajeMuerto> MensajesMuertos { get { lock (_candado) return [.. _muertos]; } }

    public void Suscribir<T>(string receptor, Func<T, CancellationToken, Task> manejador)
    {
        // El bus guarda receptores de muchos tipos en UNA lista, así que envuelve el manejador:
        // la lambda recibe object y lo convierte a T con (T)evento antes de llamarlo.
        lock (_candado)
            _receptores.Add((receptor, typeof(T), (evento, ct) => manejador((T)evento, ct)));
    }

    // Publicar = dejar la hormona en la sangre. WriteAsync en un canal sin límite termina al instante.
    public ValueTask PublicarAsync<T>(T evento, CancellationToken ct = default) where T : notnull
    {
        Interlocked.Increment(ref _pendientes);
        return _cola.Writer.WriteAsync(evento, ct);
    }

    public async Task EsperarInactivoAsync(CancellationToken ct = default)
    {
        // Volatile.Read: lee el valor más reciente aunque lo haya escrito otro hilo.
        // Consultar cada 20 ms es simple y suficiente para una demo (R8 en ARCHITECTURE.md).
        while (Volatile.Read(ref _pendientes) > 0)
            await Task.Delay(20, ct);
    }

    /// <summary>
    /// La acción de una PERSONA, después de arreglar la causa: vuelve a entregar la hormona solo a ese receptor.
    /// Pasa por la bandeja de entrada, así que reintentar algo ya procesado no produce un segundo efecto.
    /// </summary>
    public async Task<bool> ReintentarAsync(MensajeMuerto muerto, CancellationToken ct = default)
    {
        Func<object, CancellationToken, Task>? manejar;
        lock (_candado)
        {
            if (!_muertos.Remove(muerto)) return false; // ya no está: alguien lo reintentó o una reentrega lo resolvió
            // FirstOrDefault sobre tuplas: si no hay, da la tupla por defecto, y su .Manejar es null.
            manejar = _receptores.FirstOrDefault(r => r.Receptor == muerto.Receptor && r.Tipo == muerto.Evento.GetType()).Manejar;
        }
        return manejar is not null && await EntregarAsync(muerto.Receptor, muerto.Evento, manejar, ct);
    }

    // El corazón: saca cada hormona de la cola, en orden, y se la entrega a cada receptor de SU tipo.
    private async Task BombearAsync()
    {
        // await foreach + ReadAllAsync: espera (sin ocupar un hilo) hasta que haya una hormona, la entrega y vuelve a esperar.
        await foreach (var evento in _cola.Reader.ReadAllAsync())
        {
            // Se copia bajo el candado y se recorre la COPIA: si alguien se suscribe mientras tanto,
            // no cambia la lista que estamos recorriendo (eso lanzaría InvalidOperationException).
            List<(string Receptor, Type Tipo, Func<object, CancellationToken, Task> Manejar)> copia;
            lock (_candado) copia = [.. _receptores.Where(r => r.Tipo == evento.GetType())]; // [.. x]: una lista nueva con x

            foreach (var (receptor, _, manejar) in copia)
                await EntregarAsync(receptor, evento, manejar, CancellationToken.None);
                // Un receptor que falla no tumba a los demás ni al que publicó.
            Interlocked.Decrement(ref _pendientes); // esta hormona ya llegó a todos sus receptores
        }
    }

    // Escena 28: la entrega a UN receptor, en su propio método (la usan el corazón y, desde el paso 7, ReintentarAsync).
    // true = la procesó (o ya la había procesado); false = se rindió.
    private async Task<bool> EntregarAsync(string receptor, object evento, Func<object, CancellationToken, Task> manejar, CancellationToken ct)
    {
        // «as»: si el evento no es una IHormona, da null y el bus se comporta como antes.
        var hormona = evento as IHormona;
        if (_bandeja is not null && hormona is not null && !await _bandeja.PrimeraVezAsync(receptor, hormona.EventoId))
        {
            Ui.Nota($"{receptor} ignoró un duplicado de {evento.GetType().Name} ({hormona.EventoId.ToString()[..8]})");
            QuitarMuerto(receptor, evento);
            return true;
        }
        for (var intento = 1; ; intento++) // sin condición: sale con return
        {
            try
            {
                await manejar(evento, ct);
                QuitarMuerto(receptor, evento); // si una entrega posterior lo logró, ya no está muerto
                return true;
            }
            // «when»: cancelar a propósito no es una falla del receptor; esa sí se deja subir.
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                if (_politica.Reintenta(ex, intento)) // escena 34: la política decide, también por el TIPO de falla
                {
                    // Espera creciente: 1×, 2×, 4×… la espera base. TimeSpan × double da otro TimeSpan.
                    var espera = _politica.Espera * Math.Pow(2, intento - 1);
                    Ui.Nota($"{receptor} falló con {evento.GetType().Name} (intento {intento} de {_politica.Intentos}): {ex.Message}. Reintenta en {espera.TotalMilliseconds:0} ms");
                    await Task.Delay(espera, ct);
                    continue;
                }
                if (_bandeja is not null && hormona is not null) await _bandeja.OlvidarAsync(receptor, hormona.EventoId); // se podrá reintentar
                var permanente = intento < _politica.Intentos; // se rindió antes de tiempo: la política la declaró permanente
                Ui.Mal($"{receptor} falló con {evento.GetType().Name}: {ex.Message}{(permanente ? " (permanente: sin reintentos)" : "")}");
                lock (_candado) _muertos.Add(new MensajeMuerto(receptor, evento, intento, ex.Message, DateTimeOffset.UtcNow));
                return false;
            }
        }
    }

    // Por identidad (EventoId) si es una hormona; si no, por referencia: el mismo objeto.
    private void QuitarMuerto(string receptor, object evento)
    {
        var id = (evento as IHormona)?.EventoId;
        lock (_candado)
            _muertos.RemoveAll(m => m.Receptor == receptor
                                    && (id is { } e ? (m.Evento as IHormona)?.EventoId == e : ReferenceEquals(m.Evento, evento)));
    }
}

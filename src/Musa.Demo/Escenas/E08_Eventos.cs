// Escenas/E08_Eventos.cs · escena 8: el event local de C# y el bus de mensajes, en un mismo pedido.

namespace Musa.Demo.Escenas;

public sealed class E08_Eventos : IEscena
{
    public int Numero => 8;
    public string Titulo => "Programación basada en eventos: event, delegados y bus de mensajes";
    public string Idea => "Quien produce un hecho lo anuncia; quien le interesa reacciona. No se conocen entre sí.";
    public string Analogia => "Hormonas: la glándula la libera a la sangre; solo reaccionan las células con el receptor adecuado.";
    public (string, string) Entrevista => (
        "¿Diferencia entre un event de C# y un bus de mensajes?",
        "El event es en memoria y síncrono, dentro de un objeto (Pedido.EstadoCambiado). El bus desacopla "
        + "módulos o servicios con una cola: el que publica no espera, y los receptores pueden fallar o reintentar aparte.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Ventas crea un pedido: cliente 6 (Premium, Chile) compra 2 acuarelas + 1 xilografía en Providencia");
        return Task.CompletedTask;
    }
}

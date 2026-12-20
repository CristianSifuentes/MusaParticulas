// Escenas/E03_InterfazVsAbstracta.cs · escena 3: dos formas de abstraer, frente a frente.
using Musa.Demo.Dominio; // IReglaDescuento, Notificador

namespace Musa.Demo.Escenas;

public sealed class E03_InterfazVsAbstracta(IEnumerable<IReglaDescuento> reglas) : IEscena
{
    public int Numero => 3;
    public string Titulo => "Abstracción: interfaz vs clase abstracta";
    public string Idea => "Interfaz = 'qué sabes hacer'. Clase abstracta = 'qué somos y qué código compartimos'.";
    public string Analogia => "Interfaz = receptor de membrana (cualquier célula lo puede tener). Abstracta = linaje celular con ADN común.";
    public (string, string) Entrevista => (
        "¿Cuándo usarías una clase abstracta en vez de una interfaz?",
        "Cuando las implementaciones comparten código o estado y son 'del mismo tipo' (Template Method). "
        + "Si solo necesito un contrato, o una clase debe cumplir varios, uso interfaz. Por defecto: interfaz.");

    // Sin async mientras no haya nada que esperar: se devuelve una tarea ya terminada al final.
    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Interfaz IReglaDescuento: solo contrato, cero código compartido");
        foreach (var r in reglas)
            Ui.Info($"{r.GetType().Name,-22} implementa IReglaDescuento → {r.Descripcion}");

        Ui.Paso("Clase abstracta Notificador: el esqueleto Notificar() es común; Enviar() varía");
        return Task.CompletedTask;
    }
}

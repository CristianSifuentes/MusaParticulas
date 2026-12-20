// Escenas/E10_Acoplamiento.cs · escena 10: cada módulo hace una cosa completa y sabe lo mínimo de los demás.

namespace Musa.Demo.Escenas;

public sealed class E10_Acoplamiento : IEscena
{
    public int Numero => 10;
    public string Titulo => "Bajo acoplamiento y alta cohesión";
    public string Idea => "Cada módulo hace una cosa completa (cohesión) y sabe lo mínimo de los demás (acoplamiento).";
    public string Analogia => "Un órgano tiene todo lo que necesita para su función y se comunica con los demás solo por sangre y nervios.";
    public (string, string) Entrevista => (
        "¿Cómo mides o detectas acoplamiento alto?",
        "Un cambio en A obliga a cambiar B, C y D; muchos 'new' de clases concretas; constructores con 8 dependencias; "
        + "módulos que se llaman en círculo. Lo bajo con interfaces, eventos y fronteras claras entre módulos.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("¿De quién depende cada célula? (leído por reflexión de los constructores)");
        return Task.CompletedTask;
    }
}

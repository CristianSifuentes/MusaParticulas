// Escenas/E37_FilaPorReceptor.cs · escena 37: el que reintenta se atrasa solo.
using System.Diagnostics;

namespace Musa.Demo.Escenas;

public sealed class E37_FilaPorReceptor : IEscena
{
    public int Numero => 37;
    public string Titulo => "Una fila por receptor: el que reintenta se atrasa solo";
    public string Idea => "Con una sola fila, un receptor que espera su reintento detiene a todos. Con una fila por receptor, cada uno conserva su orden y su lentitud se queda en casa.";
    public string Analogia => "Cada órgano tiene su propio ritmo: si el hígado tarda en procesar algo, el corazón no deja de latir esperándolo. Comparten la sangre, no el turno.";
    public (string, string) Entrevista => (
        "Un consumidor de tu bus en memoria hace un reintento con espera de 2 segundos. ¿Qué les pasa a los demás?",
        "Si hay una sola fila, esperan los 2 segundos: el reintento bloquea la cabeza de la fila (head-of-line blocking). Le doy a "
        + "cada receptor su propia fila: la central solo reparte, y cada receptor atiende la suya en orden. El orden por receptor se "
        + "conserva; entre receptores distintos nunca estuvo garantizado. Es lo que un broker ya hace con una cola por suscriptor.");

    // Sin async hasta el paso 10: un método async sin ningún await es la advertencia CS1998.
    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · lo que dejó escrito la escena 28");
        Ui.Info("BusEnMemoria tenía UNA fila: cada hormona se entregaba a cada receptor, uno detrás de otro, y recién después la siguiente.");
        Ui.Nota("Un reintento con espera dentro de esa fila detiene a todos: Analítica esperaba a que Facturación terminara de reintentar.");

        return Task.CompletedTask;
    }
}

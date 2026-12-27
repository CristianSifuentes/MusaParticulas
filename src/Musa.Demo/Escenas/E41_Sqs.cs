// Escenas/E41_Sqs.cs · escena 41: el mismo contrato, otra nube (ElasticMQ, LocalStack o AWS).
namespace Musa.Demo.Escenas;

public sealed class E41_Sqs : IEscena
{
    public int Numero => 41;
    public string Titulo => "Amazon SQS: el mismo contrato, otra nube (ElasticMQ, LocalStack o AWS)";
    public string Idea => "SQS es una cola, no un bus: el abanico lo da SNS. Sin SNS (ElasticMQ) el publicador busca las colas por nombre; con SNS (AWS, LocalStack) no las conoce. El contrato del bus pasa igual.";
    public string Analogia => "Correo con casillas: con SNS hay un cartero que reparte a cada casilla suscrita; sin él, quien envía tiene que saber qué casillas existen y dejar una copia en cada una.";
    public (string, string) Entrevista => (
        "¿Cómo haces publicar/suscribir con SQS?",
        "SQS sola es punto a punto. Para abanico uso SNS: un tópico y una cola por consumidor, suscrita con un filtro por tipo y entrega "
        + "cruda. Cada cola tiene su cola de muertos; uso ApproximateReceiveCount para los reintentos y la visibilidad para esperar. "
        + "Las colas estándar no garantizan orden (para eso, FIFO), y todo consumidor es idempotente porque la entrega es «al menos una vez».");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Cómo se traduce a SQS");
        Ui.Info("Colas         una por receptor y tipo «musa-Receptor-Tipo», con su «…-muertos»");
        Ui.Info("Abanico       CON SNS: tópico «musa-hormonas» + suscripción filtrada por musa-tipo-clr y entrega cruda");
        Ui.Info("              SIN SNS (ElasticMQ): el publicador lista «musa-*-Tipo» y deja una copia en cada cola");
        Ui.Ok("Reintentos    SQS cuenta las recepciones (ApproximateReceiveCount); la espera es cambiar la visibilidad (en segundos)");
        Ui.Ok("Muertos       se copia a «…-muertos» y LUEGO se borra: si el proceso cae en medio, queda duplicado, nunca perdido");
        Ui.Mal("Orden         colas estándar: «lo mejor posible». Para orden estricto por receptor, colas FIFO (otro paso).");

        return Task.CompletedTask;
    }
}

// Dominio/Notificador.cs · avisar al cliente por distintos canales (clase abstracta + Template Method).
namespace Musa.Demo.Dominio;

// abstract: no se puede hacer "new Notificador()". Existe para que otras clases HEREDEN de ella.
// A diferencia de una interfaz, trae código (Notificar) y estado (_enviados) que todas las hijas comparten.
/// <summary>
/// Clase abstracta = esqueleto con código y estado compartidos (patrón Template Method).
/// Notificar() es igual para todos; solo Enviar() cambia por canal.
/// </summary>
public abstract class Notificador
{
    private int _enviados; // estado compartido: cada hija lo tiene, ninguna lo toca directamente

    public int Enviados => _enviados;
    public abstract string Canal { get; } // abstract: sin cuerpo; cada hija DEBE darlo

    // El método plantilla: los pasos y su orden son fijos. No es virtual, así ninguna hija lo cambia.
    public void Notificar(Cliente cliente, string mensaje)
    {
        var texto = $"Hola {cliente.Nombre}, {mensaje}. — Musa, arte en línea";
        Enviar(cliente, texto);                // el único paso que varía
        Interlocked.Increment(ref _enviados); // ++ seguro aunque varios hilos notifiquen a la vez
    }

    // protected: solo las hijas lo ven (y lo implementan); desde afuera se llama Notificar.
    protected abstract void Enviar(Cliente cliente, string texto);
}

/// <summary>
/// Puertos: el dominio dice QUÉ entregar; la infraestructura decide CÓMO (la consola hoy; SMTP o la API de WhatsApp mañana).
/// En un sistema real recibirían la dirección o el teléfono, que el Cliente del demo no tiene.
/// </summary>
// Un puerto por canal: el aviso por correo no recibe un WhatsApp por error, y cada adaptador se cambia por separado.
public interface IPasarelaEmail { void Enviar(int clienteId, string texto); }

/// <inheritdoc cref="IPasarelaEmail"/>
public interface IPasarelaWhatsApp { void Enviar(int clienteId, string texto); }

// ": Notificador" = HEREDA: recibe Notificar, Enviados y _enviados, y debe completar lo abstracto con override.
// Recibe su puerto por constructor. El Template Method no cambió: Notificar arma el texto, Enviar lo entrega.
public sealed class NotificadorEmail(IPasarelaEmail pasarela) : Notificador
{
    public override string Canal => "Email";
    protected override void Enviar(Cliente cliente, string texto) => pasarela.Enviar(cliente.ClienteId, texto);
}

public sealed class NotificadorWhatsApp(IPasarelaWhatsApp pasarela) : Notificador
{
    public override string Canal => "WhatsApp";
    protected override void Enviar(Cliente cliente, string texto) => pasarela.Enviar(cliente.ClienteId, texto);
}

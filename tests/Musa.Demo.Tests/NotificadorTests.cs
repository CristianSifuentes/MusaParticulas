// tests/Musa.Demo.Tests/NotificadorTests.cs · lo que ve el cliente, fijado antes de sacar la consola del dominio.
using Musa.Demo.Dominio;
using Musa.Demo.Salida;

namespace Musa.Demo.Tests;

/// <summary>
/// Caracterización de los avisos (escenas 2, 3 y 8): el texto exacto que ve el cliente y el contador heredado.
/// Se escribió ANTES de sacar la consola del dominio (R1). El cambio solo tocó el ARMADO (cada canal recibe su pasarela);
/// las expectativas son las mismas.
/// </summary>
// [Collection]: las pruebas de esta colección no corren a la vez que otras de la misma colección (abajo, el porqué).
[Collection(nameof(ConsolaCompartida))]
public class NotificadorTests
{
    private static readonly Cliente Valentina = new(94, "Valentina", "Castro", 1, 4, "Córdoba");

    [Fact]
    public void Email_y_WhatsApp_dicen_exactamente_lo_mismo_que_en_la_escena_3()
    {
        // Hoy los notificadores ESCRIBEN en la consola: la única forma de ver qué dijeron es capturarla.
        var salida = Capturar(() =>
        {
            new NotificadorEmail(new EmailEnConsola()).Notificar(Valentina, "tu certificado de autenticidad está listo");
            new NotificadorWhatsApp(new WhatsAppEnConsola()).Notificar(Valentina, "tu certificado de autenticidad está listo");
        });

        Assert.Contains("📧 [Email] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
        Assert.Contains("📱 [WhatsApp] cliente 94: Hola Valentina, tu certificado de autenticidad está listo. — Musa, arte en línea", salida);
    }

    [Fact]
    public void Cada_canal_lleva_su_propio_contador()
    {
        var email = new NotificadorEmail(new EmailEnConsola());
        Capturar(() => { email.Notificar(Valentina, "uno"); email.Notificar(Valentina, "dos"); });

        Assert.Equal(2, email.Enviados);
        Assert.Equal(0, new NotificadorWhatsApp(new WhatsAppEnConsola()).Enviados);
    }

    // Cambia Console.Out por un StringWriter, corre la acción y lo devuelve; finally restaura la consola aunque algo falle.
    private static string Capturar(Action accion)
    {
        var original = Console.Out;
        var buffer = new StringWriter();
        Console.SetOut(buffer);
        try { accion(); }
        finally { Console.SetOut(original); }
        return buffer.ToString();
    }
}

/// <summary>Las pruebas que redirigen la consola no corren en paralelo entre sí.</summary>
// Console.Out es UNO para todo el proceso: dos pruebas capturándolo a la vez se robarían la salida.
[CollectionDefinition(nameof(ConsolaCompartida), DisableParallelization = true)]
public class ConsolaCompartida;

// Escenas/E42_Observabilidad.cs · escena 42: seguir un pedido de punta a punta, aunque cambie de broker y de proceso.
using System.Collections.Concurrent;
using System.Diagnostics;
using Musa.Demo.Aplicacion;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Puertos;
using Musa.Demo.Salida;

namespace Musa.Demo.Escenas;

public sealed class E42_Observabilidad : IEscena
{
    public int Numero => 42;
    public string Titulo => "Observabilidad: seguir un pedido de punta a punta";
    public string Idea => "Cuando un pedido cruza bandejas, brokers y procesos, un log por pieza ya no alcanza. Una traza lo sigue entero: cada paso sabe de qué paso viene.";
    public string Analogia => "Un marcador radiactivo en una molécula: se inyecta una vez y se ve por cada órgano que pasa, aunque cambie de vaso sanguíneo.";
    public (string, string) Entrevista => (
        "Un cliente dice que nunca le llegó el aviso de su pedido. Tu sistema tiene un outbox, un broker y un servicio aparte. ¿Cómo lo investigas?",
        "Con trazas distribuidas: el contexto W3C (traceparent) viaja en los encabezados de cada mensaje, y cada paso abre un tramo hijo "
        + "del anterior. Lo delicado es el outbox: el contexto se guarda junto con el mensaje, para que el relevo que publica minutos "
        + "después siga en la traza del pedido. Con el id de traza veo dónde se cortó: si se publicó, si el receptor falló, cuántos "
        + "reintentos hubo, y si terminó en mensajes muertos.");

    public Task EjecutarAsync(CancellationToken ct)
    {
        Ui.Paso("Auditoría · R20, el sobre a medias");
        Ui.Info("Cada hormona tenía identidad (EventoId, escena 20), pero no hora ni rastro: no se podía ordenar ni seguir entre procesos.");
        Ui.Nota("La bandeja de salida (27), el broker (30), el proceso aparte (32) y los reintentos (28) multiplicaron los lugares donde algo se puede perder.");

        Ui.Paso("Lo que se agregó");
        Ui.Ok("OcurrioEn en cada hormona (opcional y al final; en el cable, «ocurrioEn»): la referencia del contrato se regrabó a propósito");
        Ui.Ok("Trazas: System.Diagnostics.Activity (la base de OpenTelemetry) con nombres messaging.* y el traceparent W3C en los encabezados");
        Ui.Ok("La bandeja de salida guarda el contexto con cada hormona: el relevo publica después y sigue en la traza del pedido");

        return Task.CompletedTask;
    }
}

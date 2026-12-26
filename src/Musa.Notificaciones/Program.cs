// src/Musa.Notificaciones/Program.cs · el mismo receptor, en otra casa.
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Demo.Datos;
using Musa.Demo.Dominio;
using Musa.Demo.Mensajeria;
using Musa.Demo.Salida;
using Musa.Notificaciones;

// Escena 32 · la célula Notificaciones en su PROPIO proceso. Es la misma clase que corre dentro del demo:
// cambió dónde vive, no lo que hace. Escucha la cola «musa.Notificaciones.PedidoCreado» del broker de MUSA_BUS.
Console.OutputEncoding = Encoding.UTF8;
// Sin broker este proceso no tiene a quién escuchar: falla al arrancar, con un mensaje que dice qué falta.
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS")
           ?? throw new InvalidOperationException("Falta MUSA_BUS (amqp://usuario:clave@host:5672): este proceso solo vive junto a un broker.");

// Generic Host: contenedor, configuración, logging y el ciclo de vida (Ctrl+C → apagado ordenado), sin ASP.NET.
var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders(); // la salida es la de las células, como en el demo
// Las mismas piezas que registra el demo para esta célula, y ninguna más.
builder.Services.AddSingleton<ILectorCatalogo>(_ => new CatalogoEnMemoria());
builder.Services.AddSingleton<IPasarelaEmail, EmailEnConsola>();
builder.Services.AddSingleton<IPasarelaWhatsApp, WhatsAppEnConsola>();
builder.Services.AddSingleton<Notificador, NotificadorEmail>();
builder.Services.AddSingleton<Notificador, NotificadorWhatsApp>();
builder.Services.AddSingleton<Notificaciones>();
builder.Services.AddSingleton<BandejaDeEntrada>(); // la de ESTE proceso: ver la nota en ReceptorRemoto
builder.Services.AddSingleton(new Uri(amqp));
builder.Services.AddHostedService<ReceptorRemoto>(); // el host lo arranca al iniciar y lo cancela al apagar

await builder.Build().RunAsync();

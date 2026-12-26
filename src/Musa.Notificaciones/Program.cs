// src/Musa.Notificaciones/Program.cs · el mismo receptor, en otra casa.
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Notificaciones;
using Musa.Plataforma;

// Escena 32 · Notificaciones en su PROPIO proceso. Escena 36 · y con su PROPIO código: depende solo de Musa.Contratos (las
// hormonas) y de Musa.Plataforma (el transporte). Escucha la cola «musa.Notificaciones.PedidoCreado» del broker de MUSA_BUS.
Console.OutputEncoding = Encoding.UTF8;
// Sin broker este proceso no tiene a quién escuchar: falla al arrancar, con un mensaje que dice qué falta.
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS")
           ?? throw new InvalidOperationException("Falta MUSA_BUS (amqp://usuario:clave@host:5672): este proceso solo vive junto a un broker.");

// Generic Host: contenedor, configuración, logging y el ciclo de vida (Ctrl+C → apagado ordenado), sin ASP.NET.
var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders(); // la salida es la de las células, como en el demo
// Escena 36 · SUS piezas: su directorio de clientes, sus canales y su receptor. Nada del demo.
builder.Services.AddSingleton<IDirectorioDeClientes, DirectorioEnMemoria>();
builder.Services.AddSingleton<ICanal, EmailEnConsola>();
builder.Services.AddSingleton<ICanal, WhatsAppEnConsola>();
builder.Services.AddSingleton<AvisosDePedido>();

// Escena 35 · MUSA_BANDEJA (cadena de conexión de SQL Server) = bandeja compartida entre instancias; sin ella, en memoria.
var bandejaSql = Environment.GetEnvironmentVariable("MUSA_BANDEJA");
if (string.IsNullOrWhiteSpace(bandejaSql))
    builder.Services.AddSingleton<IBandejaDeEntrada, BandejaDeEntrada>();
else
    builder.Services.AddSingleton<IBandejaDeEntrada>(await BandejaDeEntradaSql.CrearAsync(bandejaSql)); // crea la tabla si falta
builder.Services.AddSingleton(new Uri(amqp));
builder.Services.AddHostedService<ReceptorRemoto>(); // el host lo arranca al iniciar y lo cancela al apagar

await builder.Build().RunAsync();

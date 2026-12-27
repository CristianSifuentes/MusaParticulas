// Program.cs · el punto de entrada, escrito con "top-level statements":
// no hay "class Program" ni "static void Main"; el compilador los genera por ti
// y ejecuta estas líneas de arriba a abajo.
// Además es la RAÍZ DE COMPOSICIÓN: el único lugar del proyecto que conoce clases concretas.
using System.Text;                              // Encoding
using Microsoft.Extensions.Configuration;       // ConfigurationBuilder: user-secrets y variables de entorno (escena 40)
using Microsoft.Extensions.DependencyInjection; // ServiceCollection (llega con el paquete NuGet)
using Musa.Demo;                                // Ui
using Musa.Demo.Aplicacion;                     // ServicioPedidos
using Musa.Demo.Curacion;                       // Tendencias (escena 22)
using Musa.Demo.Datos;                          // ILectorCatalogo, IRepositorioPedidos y sus adaptadores
using Musa.Demo.Dominio;                        // Notificador y sus canales
using Musa.Demo.Escenas;                        // IEscena
using Musa.Demo.Mensajeria;                     // IBusDeEventos, hormonas y receptores
using Musa.Demo.Salida;                         // los adaptadores de consola de los puertos
using Musa.Plataforma.ServiceBus;               // BusServiceBus (escena 40)
using Musa.Plataforma.Sqs;
using Musa.Demo.Puertos;

// Algunas consolas (cmd de Windows) no usan UTF-8: sin esto, "·" puede salir como "?".
Console.OutputEncoding = Encoding.UTF8;

// ── 1. Registrar ─────────────────────────────────────────────────────────────────────
var servicios = new ServiceCollection();

// Los PUERTOS se registran con su adaptador. MUSA_CONN elige cuál: sin ella, memoria; con ella, SQL Server.
// Es el ÚNICO if del proyecto que sabe que existen dos catálogos: nadie más se entera.
// Singleton: uno solo para toda la app. La fábrica _ => new …() deja claro qué constructor se usa.
var conexion = Environment.GetEnvironmentVariable("MUSA_CONN");
if (string.IsNullOrWhiteSpace(conexion))
    servicios.AddSingleton<ILectorCatalogo>(_ => new CatalogoEnMemoria());
else
    servicios.AddSingleton<ILectorCatalogo>(_ => new CatalogoSqlServer(conexion));

// Singleton también: los pedidos deben sobrevivir de una escena a otra (cada escena es un scope distinto).
servicios.AddSingleton<IRepositorioPedidos, PedidosEnMemoria>();
// Un solo torrente sanguíneo para toda la app: si cada quien tuviera su bus, las hormonas no llegarían.
servicios.AddSingleton<BandejaDeEntrada>();                     // escena 20: cada receptor procesa cada hormona una vez (R18)
// Una fábrica (sp => …): el bus necesita la bandeja, y se la pide al mismo contenedor.
// Escena 28 · R19: 3 intentos con espera creciente; lo que no sale queda en mensajes muertos, por receptor.
// Escena 30 · con MUSA_BUS=amqp://… el MISMO demo corre sobre RabbitMQ: cambiar de transporte es esta línea.
// Escena 40 · con MUSA_SERVICEBUS, sobre Azure Service Bus (emulador o real). La cadena sale de dotnet user-secrets o de una
// variable de entorno (que gana): nunca del código ni del repositorio.
// El orden de las fuentes decide quién gana: la última que define la clave (aquí, el entorno).
var configuracion = new ConfigurationBuilder().AddUserSecrets(typeof(Program).Assembly, optional: true).AddEnvironmentVariables().Build();
var serviceBus = configuracion["MUSA_SERVICEBUS"];
var amqp = Environment.GetEnvironmentVariable("MUSA_BUS");
// Escena 41 · con MUSA_SQS (una URL de ElasticMQ o LocalStack, o «aws») el mismo demo corre sobre Amazon SQS; MUSA_SNS da el abanico.
var sqs = Environment.GetEnvironmentVariable("MUSA_SQS");
var politicaBus = new PoliticaDeReintentos(3, TimeSpan.FromMilliseconds(50), PoliticaDeReintentos.FallaDeclaradaPermanente); // escena 34
if (!string.IsNullOrWhiteSpace(serviceBus))
    // En el emulador, administrar va por otro puerto (MUSA_SERVICEBUS_ADMIN); en Azure, la misma cadena sirve para las dos cosas.
    servicios.AddSingleton<IBusDeEventos>(sp => BusServiceBus.ConectarAsync(serviceBus, configuracion["MUSA_SERVICEBUS_ADMIN"] ?? serviceBus,
                                                                            sp.GetRequiredService<BandejaDeEntrada>(), politicaBus).GetAwaiter().GetResult());
else if (!string.IsNullOrWhiteSpace(sqs))
    servicios.AddSingleton<IBusDeEventos>(sp =>
    {
        var (clienteSqs, clienteSns) = ClientesSqs.Desde(sqs, Environment.GetEnvironmentVariable("MUSA_SNS"));
        return BusSqs.ConectarAsync(clienteSqs, clienteSns, sp.GetRequiredService<BandejaDeEntrada>(), politicaBus).GetAwaiter().GetResult();
    });
else if (string.IsNullOrWhiteSpace(amqp))
    servicios.AddSingleton<IBusDeEventos>(sp => new BusEnMemoria(sp.GetRequiredService<BandejaDeEntrada>(), politicaBus));
else
    // .GetAwaiter().GetResult(): conectarse es async, la fábrica del contenedor no. Ocurre UNA vez, al arrancar.
    servicios.AddSingleton<IBusDeEventos>(sp => BusRabbitMq.ConectarAsync(new Uri(amqp), sp.GetRequiredService<BandejaDeEntrada>(),
                                                                          politicaBus).GetAwaiter().GetResult()); // al arrancar
// El reloj del sistema, registrado como cualquier dependencia: en las pruebas se cambia por uno fijo.
// AddSingleton(instancia): se registra un objeto ya creado, no un tipo.
servicios.AddSingleton(TimeProvider.System);

// Una regla por tipo de cliente. La calculadora recibe IEnumerable<IReglaDescuento>: todas las registradas.
servicios.AddSingleton<IReglaDescuento, DescuentoRegular>();
servicios.AddSingleton<IReglaDescuento, DescuentoPremium>();
servicios.AddSingleton<IReglaDescuento, DescuentoCorporativo>();
servicios.AddSingleton<IReglaDescuento, DescuentoVip>();      // abierto/cerrado: VIP = una línea más
// Transient: barata de crear y sin estado propio que compartir; una nueva cada vez que se pide.
servicios.AddTransient<CalculadoraDescuentos>();
// Scoped: uno por escena (una «petición»). Si mañana guarda algo por petición, no se mezcla entre escenas.
servicios.AddScoped<ServicioPedidos>();

// R1 cerrado: los notificadores reciben su pasarela; la consola es solo un adaptador.
servicios.AddSingleton<IPasarelaEmail, EmailEnConsola>();
servicios.AddSingleton<IPasarelaWhatsApp, WhatsAppEnConsola>();

// Dos registros para el MISMO tipo: quien pida IEnumerable<Notificador> recibe los dos (en este orden).
servicios.AddSingleton<Notificador, NotificadorEmail>();
servicios.AddSingleton<Notificador, NotificadorWhatsApp>();
// Los órganos: clases concretas, sin interfaz. Nadie las reemplaza; solo se conectan al bus (abajo).
servicios.AddSingleton<Inventario>();
servicios.AddSingleton<Notificaciones>();
servicios.AddSingleton<ProgramaLealtad>(); // registrado, pero todavía sin suscribir: lo conecta la escena 10

// Escena 12 · ventas por subdivisión. El ORDEN importa: primero la pieza específica, al final la red de seguridad.
servicios.AddSingleton<ILectorGeografia, GeografiaEnMemoria>();
servicios.AddSingleton<IAgrupadorGeografico, AgruparPorSubdivision>();
servicios.AddSingleton<IAgrupadorGeografico, AgruparPorPais>();
servicios.AddSingleton<AnaliticaVentas>();

// Escena 13 · organigrama (Empleados.JefeID propuesto, en memoria).
servicios.AddSingleton<ILectorOrganigrama, OrganigramaEnMemoria>();

// Escena 14 · variantes (futura tabla Variantes, en memoria). Una línea: lo demás las recibe por constructor.
servicios.AddSingleton<ILectorVariantes, VariantesEnMemoria>();

// Escena 22 · curación: proyecciones que solo leen. Se suscriben al bus como cualquier receptor.
// Singleton: la proyección que llena el bus y la que lee la escena tienen que ser la MISMA.
servicios.AddSingleton<Tendencias>();

// Escena 19 · creadores. El rol vive en la autoría, no en la persona.
servicios.AddSingleton<ILectorCreadores, CreadoresEnMemoria>();

// Escena 18 · ejemplares. La reserva es atómica: entre muchos compradores a la vez, gana uno.
servicios.AddSingleton<IRegistroReservas, ReservasEnMemoria>(); // Singleton: UN registro para todos, o no hay competencia que ganar
servicios.AddScoped<ServicioEjemplares>();

// Escena 29 · un precio acordado se usa una vez entre TODOS los pedidos (atómico, como la reserva de la 18).
servicios.AddSingleton<IRegistroAcuerdos, AcuerdosEnMemoria>(); // Singleton: un registro para todos los pedidos
servicios.AddScoped<ServicioAcuerdos>();
servicios.AddScoped<ServicioPiezaNegociada>();               // escena 31: aceptar una pieza única la aparta

// Escena 17 · vendedores. Musa es el #1; todo lo que existe le pertenece.
servicios.AddSingleton<ILectorVendedores, VendedoresEnMemoria>();

// Escena 15 · entes externos. DC17: la fuente oficial de países son los datos importados (cero llamadas externas).
// DC16: el proveedor real, si se usa, pasa por IHttpClientFactory con resiliencia estándar en el borde.
servicios.AddSingleton<IFuentePaises, PaisesImportados>();
// AddHttpClient<T>: el contenedor crea PaisesRestCountries con un HttpClient bien administrado (sin agotar sockets).
servicios.AddHttpClient<PaisesRestCountries>(c => c.BaseAddress = new Uri("https://restcountries.com/"))
         .AddStandardResilienceHandler(); // tiempo de espera, reintentos con espera creciente y circuit breaker

// Los cargos de envío (parte 2): cada uno es una pieza; el cotizador recibe TODAS las registradas.
servicios.AddSingleton<ICargoEnvio, EnvioBase>();
servicios.AddSingleton<ICargoEnvio, EmbalajeFragil>();
servicios.AddSingleton<ICargoEnvio, SeguroDeObra>();
servicios.AddSingleton<ICargoEnvio, CertificadoAutenticidad>();
servicios.AddSingleton<ICargoEnvio, EnvioInternacional>();
servicios.AddSingleton<CotizadorEnvio>();

// Los marcadores de la escena 5, uno por lifetime: el mismo tipo de objeto, tres formas de vivir.
servicios.AddSingleton<OperacionSingleton>();
servicios.AddScoped<OperacionScoped>();
servicios.AddTransient<OperacionTransient>();

// Busca en este ensamblado (Musa.Demo.dll) toda clase concreta que implemente IEscena y la
// registra. Agregar una escena = crear un archivo; este código no cambia (abierto/cerrado).
//   t is { IsClass: true, IsAbstract: false } → patrón de propiedades: «es clase y no es abstracta»
//   typeof(IEscena).IsAssignableFrom(t)        → «t se puede usar donde se pide un IEscena»
foreach (var escena in typeof(IEscena).Assembly.GetTypes()
             .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEscena).IsAssignableFrom(t)))
    servicios.AddTransient(typeof(IEscena), escena); // Transient: una instancia nueva cada vez que se pide

// ── 2. Construir ─────────────────────────────────────────────────────────────────────
// ValidateOnBuild: si una escena pide algo que nadie registró, la app falla AQUÍ, al arrancar,
// y no a mitad de la demo. ValidateScopes: prohíbe pedir un servicio Scoped desde la raíz
// (se quedaría vivo para siempre). "await using": al terminar, el contenedor se libera solo.
await using var proveedor = servicios.BuildServiceProvider(
    new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

// Conectar receptores a las hormonas. Ventas no se entera de quién escucha.
// El método del receptor se pasa SIN paréntesis: es un grupo de métodos que se convierte en el delegado Func<…>.
var bus = proveedor.GetRequiredService<IBusDeEventos>();
// Escena 32 · un receptor puede vivir en OTRO proceso (Musa.Notificaciones). Entonces este no se suscribe: la cola es la misma.
// MUSA_RECEPTORES_REMOTOS=Notificaciones,Otra → una lista separada por comas, sin espacios sueltos ni entradas vacías.
var remotos = (Environment.GetEnvironmentVariable("MUSA_RECEPTORES_REMOTOS") ?? "")
              .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (!remotos.Contains("Notificaciones"))
    bus.Suscribir<PedidoCreado>("Notificaciones", proveedor.GetRequiredService<Notificaciones>().AlCrearseUnPedido);
bus.Suscribir<PedidoEnviado>("Inventario", proveedor.GetRequiredService<Inventario>().AlEnviarseUnPedido);
bus.Suscribir<PedidoCreado>("Analítica", proveedor.GetRequiredService<AnaliticaVentas>().AlCrearseUnPedido);
bus.Suscribir<PedidoEnviado>("Curación", proveedor.GetRequiredService<Tendencias>().AlEnviarseUnPedido);

// Ctrl+C no mata el proceso de golpe: e.Cancel = true le dice a .NET «no termines tú»,
// y en su lugar avisamos al token para que la escena en curso termine ordenada.
using var cancelar = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancelar.Cancel(); };

// Escena 32 · con un broker, el relevo de la bandeja de salida da vueltas en segundo plano (en memoria no hace falta).
// «_ =»: la tarea se descarta a propósito; termina sola cuando se cancela «cancelar» (Ctrl+C).
if (!string.IsNullOrWhiteSpace(amqp) || !string.IsNullOrWhiteSpace(serviceBus) || !string.IsNullOrWhiteSpace(sqs))
    _ = new RelevoBandejaDeSalida(proveedor.GetRequiredService<IRepositorioPedidos>().BandejaDeSalida, bus, TimeSpan.FromSeconds(5))
        .CorrerAsync(cancelar.Token);

// Se pide al contenedor como cualquier consumidor: Program no sabe (ni le importa) qué adaptador llegó.
var catalogo = proveedor.GetRequiredService<ILectorCatalogo>();
Ui.Encabezado("Musa · tienda online de arte · demo de código mantenible y evolutivo");
Ui.Info($"Catálogo: {catalogo.Origen}");
Ui.Info($"Bus:      {(!string.IsNullOrWhiteSpace(serviceBus) ? "Azure Service Bus (MUSA_SERVICEBUS)" : !string.IsNullOrWhiteSpace(sqs) ? $"Amazon SQS (MUSA_SQS{(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MUSA_SNS")) && sqs != "aws" ? ", sin SNS" : " + SNS")})" : string.IsNullOrWhiteSpace(amqp) ? "en memoria (Channel)" : "RabbitMQ (MUSA_BUS)")}{(remotos.Length == 0 ? "" : $" · receptores en otro proceso: {string.Join(", ", remotos)}")}");

// Los números de escena que existen de verdad, ordenados: --todas y la T ya no suponen «de 1 a 11».
int[] numeros;
using (var scope = proveedor.CreateScope())
    numeros = [.. scope.ServiceProvider.GetServices<IEscena>().Select(e => e.Numero).Order()];

// ── 3. Correr ────────────────────────────────────────────────────────────────────────
// "args" existe sin declararlo: son los argumentos que van después de "--" en dotnet run.
// dotnet run -- --todas     → todas las escenas registradas, en orden
if (args.Contains("--todas"))
{
    foreach (var n in numeros) await Correr(n);
    return;
}
// dotnet run -- --escena 3  → corre solo esa escena
if (args.Length == 2 && args[0] == "--escena" && int.TryParse(args[1], out var unica))
{
    await Correr(unica);
    return; // en top-level statements, return termina el programa
}

// dotnet run                → menú interactivo hasta que escribas Q
while (!cancelar.IsCancellationRequested) // Ctrl+C también corta el menú
{
    // Un scope solo para listar: las escenas se piden siempre dentro de un scope.
    using (var scope = proveedor.CreateScope())
    {
        Console.WriteLine();
        foreach (var e in scope.ServiceProvider.GetServices<IEscena>().OrderBy(e => e.Numero))
            Console.WriteLine($"  {e.Numero,2}. {e.Titulo}"); // {valor,2}: alinea a la derecha en 2 espacios
        Console.WriteLine("   T. Todas en orden      Q. Salir");
    }
    Console.Write("\n¿Qué escena? ");
    var opcion = Console.ReadLine()?.Trim().ToUpperInvariant(); // ?. : si ReadLine da null (fin de la entrada), todo da null
    if (opcion is null or "Q") break;                          // patrón «or»: null o "Q" → salir
    if (opcion == "T") { foreach (var n in numeros) await Correr(n); continue; }
    if (int.TryParse(opcion, out var numero)) await Correr(numero);
}

// Función local: vive dentro de Program y ve a "proveedor". Se declara al final y se usa desde arriba.
async Task Correr(int numero)
{
    using var scope = proveedor.CreateScope(); // un scope por escena = una "petición", como en ASP.NET Core
    var escena = scope.ServiceProvider.GetServices<IEscena>().FirstOrDefault(e => e.Numero == numero);
    if (escena is null) { Ui.Mal($"No existe la escena {numero}."); return; }

    // Siempre el mismo orden: encabezado → idea y analogía → la escena → la pregunta de entrevista.
    Ui.Encabezado($"{escena.Numero}. {escena.Titulo}");
    Ui.Concepto(escena.Idea, escena.Analogia);
    try
    {
        await escena.EjecutarAsync(cancelar.Token);
    }
    catch (OperationCanceledException) when (cancelar.IsCancellationRequested) // «when»: solo NUESTRA cancelación
    {
        Ui.Mal("Cancelado por el usuario.");
        return; // sin pregunta de entrevista: la escena no terminó
    }
    Ui.Entrevista(escena.Entrevista.Pregunta, escena.Entrevista.Respuesta);
}

// Program.cs · el punto de entrada, escrito con "top-level statements":
// no hay "class Program" ni "static void Main"; el compilador los genera por ti
// y ejecuta estas líneas de arriba a abajo.
// Además es la RAÍZ DE COMPOSICIÓN: el único lugar del proyecto que conoce clases concretas.
using System.Text;                              // Encoding
using Microsoft.Extensions.DependencyInjection; // ServiceCollection (llega con el paquete NuGet)
using Musa.Demo;                                // Ui
using Musa.Demo.Escenas;                        // IEscena

// Algunas consolas (cmd de Windows) no usan UTF-8: sin esto, "·" puede salir como "?".
Console.OutputEncoding = Encoding.UTF8;

// ── 1. Registrar ─────────────────────────────────────────────────────────────────────
var servicios = new ServiceCollection();

// Busca en este ensamblado (Musa.Demo.dll) toda clase concreta que implemente IEscena y la
// registra. Agregar una escena = crear un archivo; este código no cambia (abierto/cerrado).
//   t is { IsClass: true, IsAbstract: false } → patrón de propiedades: «es clase y no es abstracta»
//   typeof(IEscena).IsAssignableFrom(t)        → «t se puede usar donde se pide un IEscena»
foreach (var escena in typeof(IEscena).Assembly.GetTypes()
             .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEscena).IsAssignableFrom(t)))
    servicios.AddTransient(typeof(IEscena), escena); // Transient: una instancia nueva cada vez que se pide

Ui.Encabezado("Musa · tienda online de arte · demo de código mantenible y evolutivo");

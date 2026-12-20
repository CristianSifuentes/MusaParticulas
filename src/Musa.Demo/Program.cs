// Program.cs · el punto de entrada, escrito con "top-level statements":
// no hay "class Program" ni "static void Main"; el compilador los genera por ti
// y ejecuta estas líneas de arriba a abajo.
using System.Text; // Encoding
using Musa.Demo;   // Ui vive en el namespace Musa.Demo

// Algunas consolas (cmd de Windows) no usan UTF-8: sin esto, "·" puede salir como "?".
Console.OutputEncoding = Encoding.UTF8;

Ui.Encabezado("Musa · tienda online de arte · demo de código mantenible y evolutivo");

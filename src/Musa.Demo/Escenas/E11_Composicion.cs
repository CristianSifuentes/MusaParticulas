// Escenas/E11_Composicion.cs · escena 11: el envío se arma juntando piezas, no heredando de un árbol.
using Musa.Demo.Datos;   // ILectorCatalogo
using Musa.Demo.Dominio; // CotizadorEnvio, ICargoEnvio, ContextoEnvio
using Musa.Demo.Puertos;

namespace Musa.Demo.Escenas;

// El cotizador (que TIENE las piezas) y las piezas mismas, para contarlas.
public sealed class E11_Composicion(ILectorCatalogo catalogo, CotizadorEnvio cotizador, IEnumerable<ICargoEnvio> cargos) : IEscena
{
    public int Numero => 11;
    public string Titulo => "Composición sobre herencia";
    public string Idea => "Arma el comportamiento juntando piezas pequeñas, en vez de heredar de un árbol cada vez más profundo.";
    public string Analogia => "Una célula no hereda 'célula-con-mitocondria-y-cilios': TIENE mitocondrias y TIENE cilios, y los combina.";
    public (string, string) Entrevista => (
        "¿Por qué se dice 'composición sobre herencia'?",
        "La herencia acopla al hijo con los detalles del padre y explota en combinaciones (Frágil×Internacional×Asegurado). "
        + "Componer piezas con una interfaz permite mezclarlas, cambiarlas en ejecución y probarlas solas. Heredo solo si hay un 'es-un' real y estable.");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        // Cuatro catálogos como diccionarios por id: cada caso de abajo es (producto, sucursal, cliente).
        var productos = (await catalogo.ProductosAsync(ct)).ToDictionary(p => p.ProductoId);
        var clientes = (await catalogo.ClientesAsync(ct)).ToDictionary(c => c.ClienteId);
        var sucursales = (await catalogo.SucursalesAsync(ct)).ToDictionary(s => s.SucursalId);
        var paises = (await catalogo.PaisesAsync(ct)).ToDictionary(p => p.PaisId);

        Ui.Paso("✗ Con herencia necesitaríamos una clase por combinación");
        Ui.Mal("EnvioPintura → EnvioPinturaFragil → EnvioPinturaFragilInternacional → EnvioPinturaFragilInternacionalAsegurado…");
        Ui.Ok($"Con composición: {cargos.Count()} piezas ICargoEnvio que el cotizador combina solo");

        // Un arreglo de tuplas con nombre, con expresión de colección.
        (int Producto, int Sucursal, int Cliente)[] casos = [(1, 3, 2), (22, 4, 8), (24, 1, 94)];
        foreach (var (productoId, sucursalId, clienteId) in casos)
        {
            var p = productos[productoId];
            var s = sucursales[sucursalId];
            var c = clientes[clienteId];
            // El envío sale del país de la sucursal y llega al país del cliente.
            var contexto = new ContextoEnvio(p, paises[s.PaisId], paises[c.PaisId]);

            Ui.Paso($"{p.NombreProducto} ({Ui.Dinero(p.Precio)}) · {s.NombreSucursal} ({paises[s.PaisId].CodigoPais}) → {c.NombreCompleto} ({paises[c.PaisId].CodigoPais})");
            // El cotizador no sabe qué piezas hay: les pregunta a todas si aplican y cuánto cobran.
            var lineas = cotizador.Cotizar(contexto);
            foreach (var (cargo, monto) in lineas)
                Ui.Info($"{cargo,-42} {Ui.Dinero(monto),10}");
            Ui.Ok($"{"Total del envío",-42} {Ui.Dinero(lineas.Sum(l => l.Monto)),10}");
        }
        Ui.Nota("¿Promo de envío gratis en diciembre? Otra pieza ICargoEnvio con monto negativo; nada más cambia.");
    }
}

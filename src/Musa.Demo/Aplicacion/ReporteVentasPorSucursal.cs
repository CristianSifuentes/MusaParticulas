// Aplicacion/ReporteVentasPorSucursal.cs · el riesgo escondido de R16: los reportes, no el pedido.
using Musa.Demo.Dominio;

namespace Musa.Demo.Aplicacion;

/// <summary>
/// Escena 21 · el riesgo escondido de R16 no está en el pedido, está en los REPORTES: el día que existan pedidos en línea,
/// un JOIN interno con Sucursales los hace desaparecer sin ningún error. Este reporte usa la versión LEFT JOIN y
/// pone los pedidos sin sucursal en su propia fila. Función de aptitud: la suma del reporte es la suma de los pedidos.
/// </summary>
// static: no guarda estado; es una función pura de (pedidos, sucursales) → filas.
public static class ReporteVentasPorSucursal
{
    // const: el nombre de la fila es parte del contrato (las pruebas lo buscan por este nombre).
    public const string EnLinea = "En línea (sin sucursal)";

    /// <summary>✗ Lo que haría un INNER JOIN: solo sobreviven los pedidos que tienen sucursal.</summary>
    // Sintaxis de consulta de LINQ: «join … on … equals …» es un JOIN INTERNO. Un SucursalId null no es igual a ninguno.
    // [.. secuencia]: expresión de colección (C# 12) que materializa la consulta en la lista que pide el tipo de retorno.
    public static IReadOnlyList<(string Sucursal, int Pedidos, decimal Total)> ConJoinInterno(IEnumerable<Pedido> pedidos, IEnumerable<Sucursal> sucursales) =>
        [.. from p in pedidos
            join s in sucursales on p.SucursalId equals s.SucursalId
            group p by s.NombreSucursal into g
            orderby g.Key
            select (g.Key, g.Count(), g.Sum(p => p.Total))];

    /// <summary>✓ LEFT JOIN: todo pedido aparece, con o sin sucursal.</summary>
    public static IReadOnlyList<(string Sucursal, int Pedidos, decimal Total)> Calcular(IEnumerable<Pedido> pedidos, IEnumerable<Sucursal> sucursales)
    {
        var nombres = sucursales.ToDictionary(s => s.SucursalId, s => s.NombreSucursal);
        // «is int id»: patrón que a la vez pregunta si NO es null y saca el valor. Si es null, cae en la fila «En línea».
        // GetValueOrDefault: una sucursal que no está en la tabla tampoco desaparece; sale con su número.
        return [.. pedidos
            .GroupBy(p => p.SucursalId is int id ? nombres.GetValueOrDefault(id, $"Sucursal #{id}") : EnLinea)
            .OrderBy(g => g.Key == EnLinea).ThenBy(g => g.Key) // false antes que true: «En línea» queda al final
            .Select(g => (g.Key, g.Count(), g.Sum(p => p.Total)))];
    }
}

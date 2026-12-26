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
    /// <summary>✗ Lo que haría un INNER JOIN: solo sobreviven los pedidos que tienen sucursal.</summary>
    // Sintaxis de consulta de LINQ: «join … on … equals …» es un JOIN INTERNO. Un SucursalId null no es igual a ninguno.
    // [.. secuencia]: expresión de colección (C# 12) que materializa la consulta en la lista que pide el tipo de retorno.
    public static IReadOnlyList<(string Sucursal, int Pedidos, decimal Total)> ConJoinInterno(IEnumerable<Pedido> pedidos, IEnumerable<Sucursal> sucursales) =>
        [.. from p in pedidos
            join s in sucursales on p.SucursalId equals s.SucursalId
            group p by s.NombreSucursal into g
            orderby g.Key
            select (g.Key, g.Count(), g.Sum(p => p.Total))];
}

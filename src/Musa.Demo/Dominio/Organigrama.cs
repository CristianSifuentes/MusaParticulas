// Dominio/Organigrama.cs · el organigrama que Musa todavía no tiene: Empleados.JefeID propuesto.
namespace Musa.Demo.Dominio;

// Musa no tiene jerarquías: ninguna tabla tiene una FK hacia sí misma. La propuesta es Empleados.JefeID → Empleados.EmpleadoID.
// Es una "lista de adyacencia": cada fila solo sabe quién es su jefe DIRECTO; el árbol aparece al preguntar recursivamente.

/// <summary>Una fila de la futura columna Empleados.JefeID. JefeId null = raíz del árbol.</summary>
public sealed record RelacionJefe(int EmpleadoId, int? JefeId);
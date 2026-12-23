// Dominio/Organigrama.cs · el organigrama que Musa todavía no tiene: Empleados.JefeID propuesto.
namespace Musa.Demo.Dominio;

// Musa no tiene jerarquías: ninguna tabla tiene una FK hacia sí misma. La propuesta es Empleados.JefeID → Empleados.EmpleadoID.
// Es una "lista de adyacencia": cada fila solo sabe quién es su jefe DIRECTO; el árbol aparece al preguntar recursivamente.

/// <summary>Una fila de la futura columna Empleados.JefeID. JefeId null = raíz del árbol.</summary>
public sealed record RelacionJefe(int EmpleadoId, int? JefeId);

/// <summary>
/// Célula que protege su invariante: si existe, es un árbol válido (jefes que existen, nadie es su propio jefe, sin ciclos).
/// Por eso los recorridos recursivos pueden confiar en que terminan.
/// </summary>
public sealed class Organigrama
{
    // Por id: cada empleado, y el id de su jefe directo (null si es raíz).
    private readonly IReadOnlyDictionary<int, Empleado> _empleados;
    private readonly IReadOnlyDictionary<int, int?> _jefeDe;

    // Constructor PRIVADO: la única puerta de entrada es Crear, que valida antes de construir.
    private Organigrama(IReadOnlyDictionary<int, Empleado> empleados, IReadOnlyDictionary<int, int?> jefeDe)
    {
        _empleados = empleados;
        _jefeDe = jefeDe;
    }

    public static Resultado<Organigrama> Crear(IEnumerable<Empleado> empleados, IEnumerable<RelacionJefe> relaciones)
    {
        var porId = empleados.ToDictionary(e => e.EmpleadoId);
        var jefeDe = new Dictionary<int, int?>();

        foreach (var r in relaciones)
        {
            if (!porId.ContainsKey(r.EmpleadoId)) return Resultado<Organigrama>.Falla($"El empleado #{r.EmpleadoId} no existe.");
            // «r.JefeId is int j»: si hay jefe, lo saca en j; la raíz (null) no entra a esta validación.
            if (r.JefeId is int j && !porId.ContainsKey(j)) return Resultado<Organigrama>.Falla($"El jefe #{j} de #{r.EmpleadoId} no existe (sería la FK).");
            if (r.JefeId == r.EmpleadoId) return Resultado<Organigrama>.Falla($"#{r.EmpleadoId} es su propio jefe (sería un CHECK).");
            jefeDe[r.EmpleadoId] = r.JefeId;
        }

        return Resultado<Organigrama>.Ok(new Organigrama(porId, jefeDe));
    }

    // Un indexador: arbol[22] se lee como un arreglo, pero busca en el diccionario.
    public Empleado this[int empleadoId] => _empleados[empleadoId];

    // Raíz = quien no tiene jefe. Puede haber más de una (un bosque); aquí habrá una sola.
    public IEnumerable<Empleado> Raices => _jefeDe.Where(r => r.Value is null).Select(r => _empleados[r.Key]);
}

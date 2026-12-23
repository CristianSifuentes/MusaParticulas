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
    // El mismo dato al revés: de un jefe a sus subordinados directos. Un ILookup devuelve vacío (nunca lanza) si no hay.
    private readonly ILookup<int, int> _subordinados;

    // Constructor PRIVADO: la única puerta de entrada es Crear, que valida antes de construir.
    private Organigrama(IReadOnlyDictionary<int, Empleado> empleados, IReadOnlyDictionary<int, int?> jefeDe)
    {
        _empleados = empleados;
        _jefeDe = jefeDe;
        // Solo las filas con jefe; r.Value!.Value: el int? ya se sabe no nulo (lo filtró el Where).
        _subordinados = jefeDe.Where(r => r.Value is not null).ToLookup(r => r.Value!.Value, r => r.Key);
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

        // Ciclos: desde cada empleado subimos por los jefes; si repetimos a alguien, no es un árbol.
        foreach (var inicio in jefeDe.Keys)
        {
            var camino = new List<int>();
            // Un for que SUBE: empieza en el empleado y pasa a su jefe mientras haya uno (actual is int a).
            for (int? actual = inicio; actual is int a; actual = jefeDe.GetValueOrDefault(a))
            {
                if (camino.Contains(a))
                    return Resultado<Organigrama>.Falla($"Ciclo: {string.Join(" → ", camino.Append(a).Select(id => $"#{id}"))}");
                camino.Add(a);
            }
        }

        return Resultado<Organigrama>.Ok(new Organigrama(porId, jefeDe));
    }

    // Un indexador: arbol[22] se lee como un arreglo, pero busca en el diccionario.
    public Empleado this[int empleadoId] => _empleados[empleadoId];

    // Raíz = quien no tiene jefe. Puede haber más de una (un bosque); aquí habrá una sola.
    public IEnumerable<Empleado> Raices => _jefeDe.Where(r => r.Value is null).Select(r => _empleados[r.Key]);

    // Order(): el lookup guarda el orden de carga; ordenar por id hace que el resultado no dependa de cómo llegaron las filas.
    public IEnumerable<Empleado> Subordinados(int jefeId) => _subordinados[jefeId].Order().Select(id => _empleados[id]);

    /// <summary>
    /// RECURSIÓN sobre un árbol: yo, y luego el recorrido de cada subordinado.
    /// Caso base implícito: quien no tiene subordinados no entra al foreach.
    /// </summary>
    public IEnumerable<(Empleado Empleado, int Nivel)> Recorrer(int empleadoId, int nivel = 0)
    {
        // yield return: entrega un elemento y se pausa hasta que quien recorre pida el siguiente.
        yield return (_empleados[empleadoId], nivel);
        foreach (var hijo in Subordinados(empleadoId))
            foreach (var x in Recorrer(hijo.EmpleadoId, nivel + 1))
                yield return x;
    }

    // Skip(1): el primero del recorrido soy yo; los descendientes son el resto.
    public IEnumerable<Empleado> Descendientes(int empleadoId) => Recorrer(empleadoId).Skip(1).Select(x => x.Empleado);

    /// <summary>
    /// SIN recursión: hacia arriba no hay ramas, es una cadena. Un ciclo while basta y no gasta pila.
    /// </summary>
    public IEnumerable<Empleado> Ancestros(int empleadoId)
    {
        var actual = _jefeDe.GetValueOrDefault(empleadoId);
        while (actual is int jefe)
        {
            yield return _empleados[jefe];
            actual = _jefeDe.GetValueOrDefault(jefe);
        }
    }

    // Ancestros sube del jefe a la raíz; Reverse lo deja de la raíz hacia abajo y Append me pone al final.
    public string Ruta(int empleadoId) =>
        string.Join(" > ", Ancestros(empleadoId).Reverse().Append(_empleados[empleadoId]).Select(e => $"{e.Nombre} #{e.EmpleadoId}"));

    /// <summary>RECURSIÓN que devuelve un valor: lo mío + lo de cada subárbol. Las ventas "suben" por el árbol.</summary>
    // Func<int, decimal>: el organigrama no sabe de pedidos; quien llama le dice cuánto vendió cada id.
    public decimal SumarRama(int empleadoId, Func<int, decimal> propioDe) =>
        propioDe(empleadoId) + Subordinados(empleadoId).Sum(h => SumarRama(h.EmpleadoId, propioDe));
}

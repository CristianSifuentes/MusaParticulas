// Escenas/E13_Organigrama.cs · escena 13: un organigrama que Musa no tiene, recorrido con recursividad.
using Musa.Demo.Datos;       // ILectorCatalogo, ILectorOrganigrama, OrganigramaEnMemoria
using Musa.Demo.Dominio;     // Organigrama, RelacionJefe, Empleado

namespace Musa.Demo.Escenas;

public sealed class E13_Organigrama(ILectorCatalogo catalogo, ILectorOrganigrama organigrama) : IEscena
{
    public int Numero => 13;
    public string Titulo => "Organigrama: jefes, empleados y recursividad";
    public string Idea => "Un árbol es un nodo más sus subárboles: una función que se llama a sí misma lo recorre sin saber cuántos niveles tiene.";
    public string Analogia => "Linaje celular: cada célula solo sabe cuál es su madre; el tejido completo aparece al preguntar \"¿y tus hijas?\" una y otra vez.";
    public (string, string) Entrevista => (
        "¿Cuándo usas recursión y cuándo un ciclo?",
        "Recursión cuando la estructura es recursiva (un árbol: cada subárbol es un árbol). Un ciclo cuando es una cadena "
        + "(subir a los jefes es una línea). Siempre con caso base y guardia de ciclos: en .NET un StackOverflow no se puede "
        + "atrapar y tumba el proceso; en SQL la CTE recursiva se corta con MAXRECURSION (100 por defecto).");

    public async Task EjecutarAsync(CancellationToken ct)
    {
        // Las tres lecturas no dependen entre sí: se lanzan juntas y Task.WhenAll espera a las tres.
        var empleadosTarea = catalogo.EmpleadosAsync(ct);
        var nuevosTarea = organigrama.PuestosNuevosAsync(ct);
        var relacionesTarea = organigrama.RelacionesAsync(ct);
        await Task.WhenAll(empleadosTarea, nuevosTarea, relacionesTarea);
        // Después de WhenAll, .Result ya no bloquea: las tareas terminaron.
        var empleados = empleadosTarea.Result.Concat(nuevosTarea.Result).ToList();
        var relaciones = relacionesTarea.Result;

        Ui.Paso("Descubrimiento: el dato que falta");
        Ui.Info("Musa no tiene jerarquías: ninguna tabla se apunta a sí misma. Propuesta: Empleados.JefeID → Empleados.EmpleadoID.");
        Ui.Info($"Por sucursal hay 2 empleados (1 nivel). Para que haya árbol se arma REGIONAL: AR + CL + EC, {relaciones.Count} filas.");
        foreach (var n in nuevosTarea.Result)
            Ui.Info($"Puesto nuevo (no existe en Musa): #{n.EmpleadoId} {n.Nombre} {n.Apellido} · {n.Cargo}");

        Ui.Paso("Auditoría: mismo nombre, distinto EmpleadoID");
        // Un HashSet para preguntar «¿está en el árbol?» en O(1).
        var enArbol = relaciones.Select(r => r.EmpleadoId).ToHashSet();
        foreach (var g in empleados.Where(e => enArbol.Contains(e.EmpleadoId))
                     .GroupBy(e => $"{e.Nombre} {e.Apellido}").Where(g => g.Count() > 1))
            Ui.Info($"{g.Key,-16} {string.Join(" · ", g.Select(e => $"#{e.EmpleadoId} {e.Cargo}"))}");
        Ui.Nota("¿Misma persona con dos puestos o error de carga? Lo decide el negocio. Por eso el árbol usa IDs, nunca nombres.");
    }
}

// tests/Musa.Demo.Tests/NucleoLimpioTests.cs · una prueba para la ARQUITECTURA, no para el negocio.
using System.Reflection;
using System.Reflection.Emit; // OpCodes: la tabla de instrucciones del IL
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Función de aptitud de la ARQUITECTURA (ARCHITECTURE.md · "Núcleo limpio"):
/// nada en Musa.Demo.Dominio puede depender de datos, mensajería, escenas, la consola ni SQL.
/// Revisa firmas Y cuerpos de métodos (el IL), así que también atrapa una llamada estática escondida como Ui.Info(...).
/// </summary>
public class NucleoLimpioTests
{
    private static readonly string[] EspaciosProhibidos =
    [
        "Musa.Demo.Datos", "Musa.Demo.Mensajeria", "Musa.Demo.Escenas", "Musa.Demo.Aplicacion", "Musa.Demo.Salida",
        "Microsoft.Data.SqlClient", "Microsoft.Extensions.DependencyInjection",
        "System.Net.Http", // DC15: el dominio nunca llama a un ente externo; eso es trabajo de un adaptador en Salida/
        "Musa.Plataforma", // escena 36: el bus, las bandejas y la consola salieron a su proyecto; el dominio no los ve
        "RabbitMQ.Client",
        // Musa.Contratos SÍ está permitido: Dinero es vocabulario compartido (shared kernel) del lenguaje publicado.
    ];

    // Ui vive en el espacio raíz «Musa.Demo» (no se puede prohibir entero: Dominio también empieza así). Se prohíbe por tipo.
    private static readonly Type[] TiposProhibidos = [typeof(Ui), typeof(Console)];

    /// <summary>
    /// Deuda registrada, no escondida. Cada excepción aquí debe tener un riesgo en ARCHITECTURE.md.
    /// Vacía desde que se cerró R1 (los notificadores escribían en consola; ahora usan puertos).
    /// </summary>
    private static readonly string[] DeudaConocida = [];

    [Fact]
    public void El_dominio_no_depende_de_nada_externo()
    {
        // Todos los tipos del ensamblado cuyo namespace es el del Pedido: el dominio entero.
        var dominio = typeof(Pedido).Assembly.GetTypes().Where(t => t.Namespace == typeof(Pedido).Namespace);

        // Una consulta LINQ con dos from: por cada tipo del dominio, cada tipo que usa.
        var violaciones = (
            from tipo in dominio
            where !DeudaConocida.Contains(RaizDe(tipo).Name)
            from usado in Referencias(tipo)
            where EsProhibido(usado)
            select $"{RaizDe(tipo).Name} → {usado.FullName}").Distinct().ToList();

        // El mensaje dice QUÉ depende de QUÉ: una prueba de arquitectura que falla debe decir dónde mirar.
        Assert.True(violaciones.Count == 0, "El dominio depende de:\n" + string.Join("\n", violaciones));
    }

    [Fact]
    public void La_deuda_conocida_sigue_existiendo()
    {
        // Si alguien paga la deuda, esta prueba avisa para quitarla de la lista (y del ARCHITECTURE.md).
        var dominio = typeof(Pedido).Assembly.GetTypes().Where(t => t.Namespace == typeof(Pedido).Namespace);
        var conDeuda = dominio.Where(t => Referencias(t).Any(EsProhibido)).Select(t => RaizDe(t).Name).Distinct();

        Assert.Equal(DeudaConocida.Order(), conDeuda.Order());
    }

    private static bool EsProhibido(Type t) =>
        TiposProhibidos.Contains(t) || EspaciosProhibidos.Any(e => t.Namespace?.StartsWith(e) == true);

    // El compilador crea clases anidadas para lambdas y async: se reportan con el nombre de la clase que las contiene.
    // internal (no private): CuracionTests (escena 22) reutiliza este lector. Visible en todo el proyecto de pruebas, no fuera.
    internal static Type RaizDe(Type t) => t.DeclaringType is null ? t : RaizDe(t.DeclaringType); // closures y async → su clase

    // ── Lectura de dependencias: firmas + IL ───────────────────────────────────────────

    private const BindingFlags Todo = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                                      | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // Todo tipo que aparece en la FIRMA de la clase (y, desde el paso 7, dentro de sus métodos).
    internal static IEnumerable<Type> Referencias(Type tipo)
    {
        var tipos = new List<Type?> { tipo.BaseType };
        tipos.AddRange(tipo.GetInterfaces());
        tipos.AddRange(tipo.GetFields(Todo).Select(f => f.FieldType));
        tipos.AddRange(tipo.GetProperties(Todo).Select(p => p.PropertyType));

        foreach (var metodo in tipo.GetMethods(Todo).Cast<MethodBase>().Concat(tipo.GetConstructors(Todo)))
        {
            if (metodo is MethodInfo mi) tipos.Add(mi.ReturnType);
            tipos.AddRange(metodo.GetParameters().Select(p => p.ParameterType));
            tipos.AddRange(TiposEnElCuerpo(metodo));
        }
        // OfType<Type>() quita los null (BaseType de una interfaz); Expandir abre arreglos y genéricos.
        return tipos.OfType<Type>().SelectMany(Expandir);
    }

    // List<Ui> o Ui[] también cuentan: se abre cada tipo compuesto hasta sus piezas.
    private static IEnumerable<Type> Expandir(Type t)
    {
        yield return t;
        if (t.HasElementType) foreach (var e in Expandir(t.GetElementType()!)) yield return e;
        if (t.IsGenericType) foreach (var g in t.GetGenericArguments().SelectMany(Expandir)) yield return g;
    }

    // Cada instrucción del IL tiene un código de 1 o 2 bytes; esta tabla traduce el código a la instrucción (con su tipo de operando).
    private static readonly Dictionary<short, OpCode> OpCodesPorValor = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null)!)
        .ToDictionary(o => o.Value);

    // Recorre el IL de un método instrucción por instrucción. Las que nombran un método, campo o tipo traen un token de 4 bytes.
    private static IEnumerable<Type> TiposEnElCuerpo(MethodBase metodo)
    {
        var il = metodo.GetMethodBody()?.GetILAsByteArray();
        if (il is null) yield break; // abstractos e interfaces no tienen cuerpo

        var genTipo = metodo.DeclaringType is { IsGenericType: true } d ? d.GetGenericArguments() : null;
        var genMetodo = metodo.IsGenericMethod ? metodo.GetGenericArguments() : null;

        for (var i = 0; i < il.Length;)
        {
            // 0xFE es el prefijo de las instrucciones de 2 bytes.
            var valor = il[i] == 0xFE ? (short)(0xFE00 | il[i + 1]) : il[i];
            i += il[i] == 0xFE ? 2 : 1;
            var op = OpCodesPorValor[valor];

            if (op.OperandType is OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineType or OperandType.InlineTok)
            {
                MemberInfo? miembro = null;
                try { miembro = metodo.Module.ResolveMember(BitConverter.ToInt32(il, i), genTipo, genMetodo); }
                catch (ArgumentException) { } // tokens de contexto genérico que no se resuelven aquí
                if (miembro is Type t) yield return t;
                else if (miembro?.DeclaringType is Type dueño) yield return dueño; // Ui.Info(...) → Ui
            }
            i += TamañoOperando(op.OperandType, il, i);
        }
    }

    // Cuántos bytes ocupa el operando de cada instrucción: para saltar al inicio de la siguiente.
    private static int TamañoOperando(OperandType tipo, byte[] il, int i) => tipo switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, i), // cuántos destinos + 4 bytes por destino
        _ => 4,
    };
}

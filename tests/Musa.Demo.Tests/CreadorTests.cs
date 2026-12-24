// tests/Musa.Demo.Tests/CreadorTests.cs · quién creó cada cosa, sin inventarlo.
using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 19. Sin caracterización nueva: la escena no toca nada existente
/// (la autoría es una relación nueva, no una columna en Productos), y las 79 pruebas anteriores siguen sin cambios.
/// </summary>
public class CreadorTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly CreadoresEnMemoria Lector = new(Catalogo);

    private static async Task<IReadOnlyDictionary<int, Creador>> CreadoresAsync() =>
        (await Lector.CreadoresAsync()).ToDictionary(c => c.CreadorId);

    [Fact]
    public async Task Berger_es_el_autor_de_Modos_de_Ver()
    {
        var de = Autorias.De(31, await Lector.AutoriasAsync(), await CreadoresAsync());

        // Se comparan tuplas (nombre, rol): más fácil de leer que comparar el record Creador completo.
        Assert.Equal([("John Berger", RolCreador.Autor)], de.Select(d => (d.Creador.Nombre, d.Rol)));
    }
}

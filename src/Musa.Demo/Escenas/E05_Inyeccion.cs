// Escenas/E05_Inyeccion.cs · escena 5: inyección de dependencias y los tres tiempos de vida.

namespace Musa.Demo.Escenas;

// Marcadores para ver los tiempos de vida con un Id corto.
// Cada instancia nace con su propio Guid; [..8] toma los primeros 8 caracteres (un rango, C# 8).
public abstract class Operacion { public string Id { get; } = Guid.NewGuid().ToString()[..8]; }
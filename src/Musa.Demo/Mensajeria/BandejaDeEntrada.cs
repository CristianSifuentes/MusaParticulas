// Mensajeria/BandejaDeEntrada.cs · la identidad de cada hormona y la memoria de cada receptor.

namespace Musa.Demo.Mensajeria;

/// <summary>
/// Escena 20 · DC21 (mínimo): toda hormona tiene identidad. El EventoId nace con el evento y viaja con él:
/// si el mismo hecho llega dos veces, trae el mismo id. Dos hechos distintos con el mismo contenido traen ids distintos.
/// </summary>
public interface IHormona
{
    Guid EventoId { get; }
}
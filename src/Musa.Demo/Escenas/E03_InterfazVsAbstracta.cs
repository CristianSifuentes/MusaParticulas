// Escenas/E03_InterfazVsAbstracta.cs · escena 3: dos formas de abstraer, frente a frente.
using Musa.Demo.Dominio; // IReglaDescuento, Notificador

namespace Musa.Demo.Escenas;

public sealed class E03_InterfazVsAbstracta
{
    public int Numero => 3;
    public string Titulo => "Abstracción: interfaz vs clase abstracta";
    public string Idea => "Interfaz = 'qué sabes hacer'. Clase abstracta = 'qué somos y qué código compartimos'.";
    public string Analogia => "Interfaz = receptor de membrana (cualquier célula lo puede tener). Abstracta = linaje celular con ADN común.";
}

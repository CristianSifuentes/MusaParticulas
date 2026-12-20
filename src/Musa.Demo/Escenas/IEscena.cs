// Escenas/IEscena.cs · el contrato que cumplirá cada escena (cada concepto del demo).
// interface: dice QUÉ sabe hacer una escena, nunca CÓMO. La "I" inicial es convención de .NET.
// Sus miembros son públicos sin escribir "public": un contrato no tiene nada privado.
namespace Musa.Demo.Escenas; // la carpeta Escenas/ se refleja en el namespace

/// <summary>Cada concepto es una escena. Program.cs no conoce ninguna concreta: las recibe del contenedor.</summary>
public interface IEscena
{
    int Numero { get; }    // { get; }: solo lectura; cada escena decide de dónde sale el valor
    string Titulo { get; } // lo que se ve en el menú
    string Idea { get; }     // el concepto en una frase
    string Analogia { get; } // la imagen que lo hace fácil de recordar
    (string Pregunta, string Respuesta) Entrevista { get; } // tupla con nombres: dos valores sin crear una clase

    // async desde el día uno: Task permite usar await adentro; el CancellationToken permite detenerla (Ctrl+C).
    Task EjecutarAsync(CancellationToken ct);
}

// tests/Musa.Demo.IntegracionTests/ContratoSqsLocalStack.cs · el mismo contrato, contra LocalStack (SNS + SQS como en AWS), si hay token.

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Se salta si no hay Docker o si no está LOCALSTACK_AUTH_TOKEN en el entorno: LocalStack exige una cuenta para arrancar.
/// El token es TUYO: se lee del entorno y se le pasa al contenedor, nunca se escribe ni se imprime.
/// </summary>
public sealed class FactConLocalStackAttribute : FactAttribute
{
    public FactConLocalStackAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LOCALSTACK_AUTH_TOKEN")))
            Skip = "Sin LOCALSTACK_AUTH_TOKEN: LocalStack exige una cuenta (export LOCALSTACK_AUTH_TOKEN=… en tu terminal).";
        else if (new FactConDockerAttribute().Skip is { } sinDocker)
            Skip = sinDocker;
    }
}

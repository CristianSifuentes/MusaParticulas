// tests/Musa.Demo.IntegracionTests/ContratoSqsLocalStack.cs · el mismo contrato, contra LocalStack (SNS + SQS como en AWS), si hay token.
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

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

/// <summary>Escena 41 · LocalStack: SNS + SQS como en AWS, en tu máquina. Solo se levanta si hay token (si no, ni se descarga).</summary>
public sealed class LocalStackReal : IAsyncLifetime
{
    private IContainer? _contenedor;

    public string Url => $"http://{_contenedor!.Hostname}:{_contenedor.GetMappedPublicPort(4566)}";

    public async Task InitializeAsync()
    {
        var token = Environment.GetEnvironmentVariable("LOCALSTACK_AUTH_TOKEN");
        if (string.IsNullOrWhiteSpace(token)) return; // las pruebas se saltan: no se descarga nada
        _contenedor = new ContainerBuilder("localstack/localstack:latest")
            .WithEnvironment("LOCALSTACK_AUTH_TOKEN", token)
            .WithEnvironment("SERVICES", "sqs,sns")
            .WithPortBinding(4566, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(4566).ForPath("/_localstack/health")))
            .Build();
        await _contenedor.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_contenedor is not null) await _contenedor.DisposeAsync();
    }
}

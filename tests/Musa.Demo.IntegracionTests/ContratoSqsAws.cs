// tests/Musa.Demo.IntegracionTests/ContratoSqsAws.cs · el contrato contra AWS real (solo si lo habilitas) y la limpieza, probada sin AWS.
using Musa.Plataforma.Sqs;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// AWS real puede costar: estas pruebas corren SOLO si las habilitas a propósito (MUSA_PRUEBAS_AWS=1) y hay credenciales en
/// la cadena estándar de AWS (perfil en ~/.aws o variables AWS_*). Nunca se escribe una clave en el repositorio.
/// </summary>
public sealed class FactConAwsAttribute : FactAttribute
{
    public FactConAwsAttribute()
    {
        var hayCredenciales = Environment.GetEnvironmentVariable("AWS_PROFILE") is not null
                              || Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID") is not null
                              || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aws", "credentials"));
        if (Environment.GetEnvironmentVariable("MUSA_PRUEBAS_AWS") != "1")
            Skip = "AWS real puede costar: habilítalo con MUSA_PRUEBAS_AWS=1 (y AWS_REGION).";
        else if (!hayCredenciales)
            Skip = "Sin credenciales de AWS (perfil en ~/.aws o variables AWS_*).";
    }
}

/// <summary>Lo que sí se puede probar sin AWS: que la limpieza borra todas las colas del bus (contra ElasticMQ).</summary>
public sealed class LimpiezaSqsTests(ElasticMqReal elasticMq) : IClassFixture<ElasticMqReal>
{
    [FactConDocker]
    public async Task BorrarRecursos_no_deja_colas_del_bus()
    {
        var sqs = elasticMq.Cliente();
        var prefijo = $"p{Guid.NewGuid():N}"[..12];
        await using var bus = await BusSqs.ConectarAsync(sqs, sns: null, prefijo: prefijo);
        bus.Suscribir<PedidoCreado>("Notificaciones", (_, _) => Task.CompletedTask);
        bus.Suscribir<PedidoEnviado>("Inventario", (_, _) => Task.CompletedTask);
        Assert.Equal(4, (await sqs.ListQueuesAsync(prefijo)).QueueUrls?.Count); // 2 colas + 2 de muertos

        await bus.DisposeAsync();
        await bus.BorrarRecursosAsync();

        Assert.Empty((await sqs.ListQueuesAsync(prefijo)).QueueUrls ?? []);
    }
}

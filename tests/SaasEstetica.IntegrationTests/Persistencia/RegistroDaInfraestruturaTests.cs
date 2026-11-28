using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.Infrastructure.Persistencia.Interceptadores;

namespace SaasEstetica.IntegrationTests.Persistencia;

public class RegistroDaInfraestruturaTests
{
    [Fact]
    public void AddInfraestrutura_registra_o_contexto_com_os_interceptadores()
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:SaasEstetica"] = "Server=127.0.0.1;Database=registro" })
            .Build();
        // Quem registra o ITenantContext é o host (a Web); aqui entra um fixo.
        using var servicos = new ServiceCollection()
            .AddScoped<ITenantContext>(_ => new TenantFixo())
            .AddInfraestrutura(configuracao)
            .BuildServiceProvider();
        using var escopo = servicos.CreateScope();

        var contexto = escopo.ServiceProvider.GetRequiredService<SaasEsteticaDbContext>();
        var interceptadores = contexto.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()!.Interceptors!;

        Assert.Contains(interceptadores, i => i is AuditoriaInterceptor);
        Assert.Contains(interceptadores, i => i is DatasEmUtcInterceptor);
        Assert.Contains(interceptadores, i => i is TenantInterceptor);
    }

    [Fact]
    public void Sem_connection_string_a_aplicacao_nao_sobe()
    {
        var semConnectionString = new ConfigurationBuilder().Build();

        var erro = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInfraestrutura(semConnectionString));

        Assert.Contains("ConnectionStrings:SaasEstetica", erro.Message);
    }
}

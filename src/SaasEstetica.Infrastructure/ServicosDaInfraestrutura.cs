using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.Infrastructure.Persistencia.Interceptadores;
using SaasEstetica.Infrastructure.Tenancy;

namespace SaasEstetica.Infrastructure;

public static class ServicosDaInfraestrutura
{
    private const string NomeDaConnectionString = "SaasEstetica";

    public static IServiceCollection AddInfraestrutura(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(NomeDaConnectionString);

        // O dotnet ef monta a aplicação para gerar migrations e scripts, e nessa hora o banco não é usado.
        if (string.IsNullOrWhiteSpace(connectionString) && !EF.IsDesignTime)
            throw new InvalidOperationException($"Configure ConnectionStrings:{NomeDaConnectionString}.");

        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<SaasEsteticaDbContext>((provider, options) =>
            options.ConfigurarPersistencia(connectionString, provider.GetRequiredService<TimeProvider>()));
        services.AddScoped<ICatalogoDeTenants, CatalogoDeTenants>();

        return services;
    }

    /// <summary>
    /// Provedor e interceptadores do banco. Os testes de integração usam o mesmo método,
    /// para gravar com as mesmas convenções da aplicação.
    /// </summary>
    public static TBuilder ConfigurarPersistencia<TBuilder>(this TBuilder options, string? connectionString, TimeProvider relogio)
        where TBuilder : DbContextOptionsBuilder
    {
        options
            .UseSqlServer(connectionString)
            .AddInterceptors(new AuditoriaInterceptor(relogio), new DatasEmUtcInterceptor(), new TenantInterceptor(), new SessaoDoTenantInterceptor());
        return options;
    }
}

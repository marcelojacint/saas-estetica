using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Cadastro;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure.Cadastro;
using SaasEstetica.Infrastructure.Email;
using SaasEstetica.Infrastructure.Identidade;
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
        AddIdentidade(services);
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.Secao));
        services.AddScoped<IEnvioDeEmail, EnvioDeEmailSmtp>();
        services.AddScoped<ICadastroDeEstabelecimentos, CadastroDeEstabelecimentos>();
        services.AddScoped<CadastrarEstabelecimento>();

        return services;
    }

    /// <summary>
    /// Contas da equipe (spec 040): senha de 8 caracteres ou mais sem regra de composição, bloqueio de 15 minutos
    /// depois de 5 erros e link de recuperação de 1 hora. Link de confirmação do e-mail de 48 horas (spec 037).
    /// O cookie de login é configurado na Web.
    /// </summary>
    private static void AddIdentidade(IServiceCollection services)
    {
        services.AddIdentityCore<Usuario>(o =>
            {
                o.User.RequireUniqueEmail = true;
                // O nome de usuário é o próprio e-mail, já validado no caso de uso; e-mail com acento ou apóstrofo é válido.
                o.User.AllowedUserNameCharacters = "";
                o.Tokens.EmailConfirmationTokenProvider = ConfirmacaoDeEmailTokenProvider.Nome;
                o.Password.RequiredLength = RegrasDaSenha.TamanhoMinimo;
                o.Password.RequiredUniqueChars = 1;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<SaasEsteticaDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddTokenProvider<ConfirmacaoDeEmailTokenProvider>(ConfirmacaoDeEmailTokenProvider.Nome)
            .AddPasswordValidator<SenhaDiferenteDoEmail>()
            .AddClaimsPrincipalFactory<ClaimsDoUsuario>();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
        services.AddScoped<IContasDaEquipe, ContasDaEquipe>();
        services.AddScoped<Entrar>();
        services.AddScoped<Sair>();
        services.AddScoped<PedirRecuperacaoDeSenha>();
        services.AddScoped<RedefinirSenha>();
        services.AddScoped<EmailDeConfirmacao>();
        services.AddScoped<ConfirmarEmail>();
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

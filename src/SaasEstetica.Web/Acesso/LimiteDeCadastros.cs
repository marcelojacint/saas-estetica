using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace SaasEstetica.Web.Acesso;

/// <summary>Seção "LimiteDeCadastros" do appsettings: 5 envios do formulário de cadastro por hora por IP.</summary>
public sealed class LimiteDeCadastrosOptions
{
    public const string Secao = "LimiteDeCadastros";

    public int PermitidosPorJanela { get; set; } = 5;

    public TimeSpan Janela { get; set; } = TimeSpan.FromHours(1);
}

/// <summary>
/// Limite de envios do cadastro público por endereço de rede (spec 037, R8). Cada envio cria um estabelecimento
/// e manda um e-mail, então é a página pública que mais precisa do limite. CAPTCHA e o resto das páginas
/// públicas ficam no E10-06. Atrás do proxy do App Service, o IP certo depende dos forwarded headers do deploy.
/// </summary>
public static class LimiteDeCadastros
{
    public const string Politica = "cadastro";

    public static IServiceCollection AddLimiteDeCadastros(this IServiceCollection services, IConfiguration configuracao)
    {
        services.Configure<LimiteDeCadastrosOptions>(configuracao.GetSection(LimiteDeCadastrosOptions.Secao));
        services.AddRateLimiter(o =>
        {
            // Sem corpo: a página de erro (/erro/429) mostra a mensagem.
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(Politica, contexto =>
            {
                var limite = contexto.RequestServices.GetRequiredService<IOptions<LimiteDeCadastrosOptions>>().Value;
                var ip = contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limite.PermitidosPorJanela,
                    Window = limite.Janela,
                    QueueLimit = 0,
                });
            });
        });
        return services;
    }
}

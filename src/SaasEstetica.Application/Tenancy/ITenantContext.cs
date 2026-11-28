using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Application.Tenancy;

/// <summary>
/// O estabelecimento da requisição atual. Fica vazio fora de um estabelecimento: página inicial,
/// área Plataforma e jobs que ainda não escolheram um tenant.
/// </summary>
public interface ITenantContext
{
    TenantAtual? Atual { get; }

    /// <summary>
    /// Ligado só pela área Plataforma, de forma explícita (<see cref="IAcessoDaPlataforma"/>): a sessão do banco
    /// passa a enxergar todos os tenants. O filtro de consulta do EF continua valendo até ser ignorado no código.
    /// </summary>
    bool AcessoDaPlataforma { get; }
}

/// <summary>Liga o acesso da Plataforma aos dados de todos os tenants na requisição atual.</summary>
public interface IAcessoDaPlataforma
{
    /// <summary>Só funciona na área Plataforma e fica no log de segurança com quem pediu e por quê.</summary>
    void Habilitar(string motivo);
}

/// <summary>
/// Define o tenant de um escopo que ainda não tem um. Serve ao cadastro (spec 037), que cria o estabelecimento
/// e grava os dados dele num escopo próprio, com as três barreiras de isolamento valendo. Escopo que já tem
/// tenant recusa a troca.
/// </summary>
public interface IDefinicaoDoTenant
{
    void Definir(TenantAtual tenant);
}

/// <summary>Os dados do catálogo que a requisição precisa do tenant.</summary>
public sealed record TenantAtual(Guid Id, string Slug, string Nome, StatusDoTenant Status, string Fuso);

/// <summary>Consulta o catálogo de tenants, que é global e não passa pelo filtro de tenant.</summary>
public interface ICatalogoDeTenants
{
    Task<TenantAtual?> BuscarPorSlugAsync(string slug, CancellationToken cancellationToken);

    Task<TenantAtual?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>Logs de segurança: violações de isolamento e acessos da Plataforma.</summary>
public static class LogDeSeguranca
{
    public const string Categoria = "SaasEstetica.Seguranca";

    public const int ViolacaoDeIsolamento = 1001;

    public const int AcessoDaPlataforma = 1002;
}

public static class ClaimsDoTenant
{
    /// <summary>Claim com o Id do tenant do usuário logado na equipe. Quem emite é o login (card E03-01).</summary>
    public const string TenantId = "tenant_id";
}

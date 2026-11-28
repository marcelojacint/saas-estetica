namespace SaasEstetica.Domain.Tenants;

/// <summary>
/// Um estabelecimento no catálogo de tenants. O catálogo é global: não tem TenantId, fica sempre no
/// banco principal e não passa pelo filtro de tenant nem pela RLS (docs/arquitetura.md, seção 3.2).
/// </summary>
public sealed class Tenant : Entidade
{
    public const string FusoPadrao = "America/Sao_Paulo";

    public Tenant(string slug, string nome, string fuso = FusoPadrao)
    {
        Slug = slug;
        Nome = nome;
        Fuso = fuso;
    }

    /// <summary>Endereço da página pública: /{slug}. As regras de formato chegam com o cadastro (card E02-06).</summary>
    public string Slug { get; private set; }

    public string Nome { get; private set; }

    public StatusDoTenant Status { get; private set; } = StatusDoTenant.Teste;

    /// <summary>Fuso IANA usado para mostrar as datas, que o banco guarda em UTC.</summary>
    public string Fuso { get; private set; }

    /// <summary>Nome do segredo com a connection string do banco próprio. Vazio: banco compartilhado (ADR 0002).</summary>
    public string? BancoDedicado { get; private set; }
}

namespace SaasEstetica.Domain.Tenants;

/// <summary>
/// Um estabelecimento (a empresa que assina) no catálogo de tenants. O catálogo é global: não tem TenantId e
/// não passa pelo filtro de tenant nem pela RLS. Todos os dados do estabelecimento ficam no mesmo banco e
/// apontam para ele por chave estrangeira (ADR 0005).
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
}

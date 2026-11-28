namespace SaasEstetica.Web.Tenancy;

/// <summary>Áreas do MVC e de onde cada uma tira o tenant (docs/arquitetura.md, seção 2).</summary>
public static class AreasDoSite
{
    /// <summary>/{slug}: o tenant vem do slug da URL.</summary>
    public const string Publico = "Publico";

    /// <summary>/painel: o tenant vem da claim tenant_id do usuário logado.</summary>
    public const string Painel = "Painel";

    /// <summary>/plataforma: sem tenant; acesso a um tenant só de forma explícita e auditada.</summary>
    public const string Plataforma = "Plataforma";
}

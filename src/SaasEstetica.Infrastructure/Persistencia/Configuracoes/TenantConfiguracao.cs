using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Infrastructure.Persistencia.Configuracoes;

/// <summary>
/// Catálogo global: sem TenantId e fora da RLS. É a exceção à regra dos índices começarem por TenantId,
/// porque o slug identifica o estabelecimento entre todos os outros.
/// </summary>
internal sealed class TenantConfiguracao : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> tenant)
    {
        tenant.ToTable("Tenants");
        tenant.Property(t => t.Slug).HasMaxLength(60).IsUnicode(false);
        tenant.HasIndex(t => t.Slug).IsUnique();
        tenant.Property(t => t.Nome).HasMaxLength(120);
        tenant.Property(t => t.Fuso).HasMaxLength(50).IsUnicode(false);
        tenant.Property(t => t.BancoDedicado).HasMaxLength(100).IsUnicode(false);
    }
}

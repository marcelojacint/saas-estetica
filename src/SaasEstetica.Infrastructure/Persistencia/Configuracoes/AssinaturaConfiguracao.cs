using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaasEstetica.Domain.Assinaturas;

namespace SaasEstetica.Infrastructure.Persistencia.Configuracoes;

/// <summary>Uma assinatura por estabelecimento (spec 037). O filtro de tenant e a chave para a empresa vêm da convenção.</summary>
internal sealed class AssinaturaConfiguracao : IEntityTypeConfiguration<Assinatura>
{
    public void Configure(EntityTypeBuilder<Assinatura> assinatura)
    {
        assinatura.ToTable("Assinaturas");
        assinatura.HasIndex(a => a.TenantId).IsUnique();
    }
}

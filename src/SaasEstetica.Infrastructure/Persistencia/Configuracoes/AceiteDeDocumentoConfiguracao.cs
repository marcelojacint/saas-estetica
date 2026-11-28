using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaasEstetica.Domain.Documentos;
using SaasEstetica.Infrastructure.Identidade;

namespace SaasEstetica.Infrastructure.Persistencia.Configuracoes;

/// <summary>Aceites dos termos e da política (spec 037). A mesma conta não aceita duas vezes a mesma versão.</summary>
internal sealed class AceiteDeDocumentoConfiguracao : IEntityTypeConfiguration<AceiteDeDocumento>
{
    public void Configure(EntityTypeBuilder<AceiteDeDocumento> aceite)
    {
        aceite.ToTable("AceitesDeDocumentos");
        aceite.Property(a => a.Versao).HasMaxLength(20).IsUnicode(false);
        aceite.HasOne<Usuario>().WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        aceite.HasIndex(a => new { a.TenantId, a.UsuarioId, a.Documento, a.Versao }).IsUnique();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SaasEstetica.Infrastructure.Identidade;

/// <summary>
/// Ajustes sobre a configuração padrão do Identity. Os índices únicos padrão (nome e e-mail no sistema
/// inteiro) viram únicos dentro do estabelecimento, começando por TenantId (AGENTS.md, regra 1).
/// </summary>
internal sealed class UsuarioConfiguracao : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> usuario)
    {
        usuario.ToTable("Usuarios");
        usuario.Property(u => u.Id).ValueGeneratedNever();
        usuario.Property(u => u.Nome).HasMaxLength(100);

        RemoverIndice(usuario, nameof(Usuario.NormalizedUserName));
        RemoverIndice(usuario, nameof(Usuario.NormalizedEmail));
        usuario.HasIndex(u => new { u.TenantId, u.NormalizedUserName }).IsUnique().HasDatabaseName("UserNameIndex");
        usuario.HasIndex(u => new { u.TenantId, u.NormalizedEmail }).IsUnique().HasDatabaseName("EmailIndex");
    }

    private static void RemoverIndice(EntityTypeBuilder<Usuario> usuario, string propriedade)
    {
        var indice = usuario.Metadata.FindIndex([usuario.Metadata.GetProperty(propriedade)]);
        if (indice is not null)
            usuario.Metadata.RemoveIndex(indice);
    }
}

internal sealed class ClaimDoUsuarioConfiguracao : IEntityTypeConfiguration<ClaimDoUsuario>
{
    public void Configure(EntityTypeBuilder<ClaimDoUsuario> claim) => claim.ToTable("ClaimsDeUsuario");
}

internal sealed class LoginDoUsuarioConfiguracao : IEntityTypeConfiguration<LoginDoUsuario>
{
    public void Configure(EntityTypeBuilder<LoginDoUsuario> login) => login.ToTable("LoginsDeUsuario");
}

internal sealed class TokenDoUsuarioConfiguracao : IEntityTypeConfiguration<TokenDoUsuario>
{
    public void Configure(EntityTypeBuilder<TokenDoUsuario> token) => token.ToTable("TokensDeUsuario");
}

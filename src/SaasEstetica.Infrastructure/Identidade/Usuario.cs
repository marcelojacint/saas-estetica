using Microsoft.AspNetCore.Identity;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Domain;

namespace SaasEstetica.Infrastructure.Identidade;

/// <summary>
/// Conta de uma pessoa da equipe num estabelecimento (ASP.NET Core Identity). Como todo dado de
/// estabelecimento, é <see cref="ITenantOwned"/>: o mesmo e-mail pode ter contas em estabelecimentos
/// diferentes, cada uma com senha, bloqueio e sessão próprios.
/// </summary>
public sealed class Usuario : IdentityUser<Guid>, ITenantOwned
{
    /// <summary>Conta nova com o e-mail ainda não confirmado: o painel só abre depois da confirmação (spec 037).</summary>
    public Usuario(string email, string nome, Papel papel)
    {
        Nome = nome;
        Papel = papel;
        Id = Guid.CreateVersion7();
        UserName = email;
        Email = email;
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    public Guid TenantId { get; private set; }

    /// <summary>Nome da pessoa, como aparece no painel e nos e-mails.</summary>
    public string Nome { get; private set; }

    /// <summary>Papel no estabelecimento; vira a claim de papel no login (docs/permissoes.md).</summary>
    public Papel Papel { get; private set; }

    /// <summary>Quando saiu o último link de confirmação do e-mail. Limita os reenvios.</summary>
    public DateTimeOffset? ConfirmacaoDeEmailEnviadaEm { get; private set; }

    public void RegistrarEnvioDaConfirmacao(DateTimeOffset agora) => ConfirmacaoDeEmailEnviadaEm = agora;
}

// Tabelas auxiliares do Identity, também isoladas por tenant.
public sealed class ClaimDoUsuario : IdentityUserClaim<Guid>, ITenantOwned
{
    public Guid TenantId { get; private set; }
}

public sealed class LoginDoUsuario : IdentityUserLogin<Guid>, ITenantOwned
{
    public Guid TenantId { get; private set; }
}

public sealed class TokenDoUsuario : IdentityUserToken<Guid>, ITenantOwned
{
    public Guid TenantId { get; private set; }
}

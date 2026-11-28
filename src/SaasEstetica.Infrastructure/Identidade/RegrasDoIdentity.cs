using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Infrastructure.Identidade;

/// <summary>Recusa senha igual ao e-mail (spec 040, FR-012).</summary>
internal sealed class SenhaDiferenteDoEmail : IPasswordValidator<Usuario>
{
    public const string Codigo = "SenhaIgualAoEmail";

    public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user, string? password) =>
        Task.FromResult(RegrasDaSenha.IgualAoEmail(password, user.Email)
            ? IdentityResult.Failed(new IdentityError { Code = Codigo, Description = "Senha igual ao e-mail." })
            : IdentityResult.Success);
}

/// <summary>Acrescenta a claim tenant_id (o painel descobre o estabelecimento por ela) e a claim de papel (as políticas usam).</summary>
internal sealed class ClaimsDoUsuario(UserManager<Usuario> usuarios, IOptions<IdentityOptions> opcoes)
    : UserClaimsPrincipalFactory<Usuario>(usuarios, opcoes)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario user)
    {
        var identidade = await base.GenerateClaimsAsync(user);
        identidade.AddClaim(new Claim(ClaimsDoTenant.TenantId, user.TenantId.ToString()));
        identidade.AddClaim(new Claim(identidade.RoleClaimType, user.Papel.ToString()));
        return identidade;
    }
}

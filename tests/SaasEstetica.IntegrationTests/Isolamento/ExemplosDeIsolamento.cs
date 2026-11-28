using SaasEstetica.Application.Acesso;
using SaasEstetica.Domain.Assinaturas;
using SaasEstetica.Domain.Documentos;
using SaasEstetica.Infrastructure.Identidade;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Um exemplo de cada entidade ITenantOwned, para o teste de isolamento gravar nos tenants A e B.
/// Entidade nova do tenant entra aqui (AGENTS.md, regra 1); o teste falha enquanto faltar.
/// O exemplo devolve tudo o que precisa ser gravado, na ordem: um agendamento, por exemplo, vem junto
/// com a cliente, a profissional e o serviço dele. Cada chamada cria objetos novos.
/// </summary>
public static class ExemplosDeIsolamento
{
    public static IReadOnlyDictionary<Type, Func<IEnumerable<object>>> Todos { get; } = new Dictionary<Type, Func<IEnumerable<object>>>
    {
        [typeof(RegistroDoTenant)] = () => [new RegistroDoTenant("exemplo de isolamento")],
        [typeof(Usuario)] = () => [UsuarioDeExemplo()],
        [typeof(ClaimDoUsuario)] = () => ComUsuario(u => new ClaimDoUsuario { UserId = u.Id, ClaimType = "exemplo", ClaimValue = "1" }),
        [typeof(LoginDoUsuario)] = () => ComUsuario(u => new LoginDoUsuario { UserId = u.Id, LoginProvider = "Exemplo", ProviderKey = Guid.NewGuid().ToString(), ProviderDisplayName = "Exemplo" }),
        [typeof(TokenDoUsuario)] = () => ComUsuario(u => new TokenDoUsuario { UserId = u.Id, LoginProvider = "Exemplo", Name = "exemplo", Value = "1" }),
        [typeof(Assinatura)] = () => [Assinatura.IniciarTeste(DateTimeOffset.UtcNow)],
        [typeof(AceiteDeDocumento)] = () => ComUsuario(u => new AceiteDeDocumento(u.Id, DocumentoLegal.TermosDeUso, "0.1", DateTimeOffset.UtcNow)),
    };

    private static Usuario UsuarioDeExemplo()
    {
        var email = $"{Guid.NewGuid():N}@isolamento.local";
        return new Usuario(email, "Pessoa de exemplo", Papel.Dono) { NormalizedEmail = email.ToUpperInvariant(), NormalizedUserName = email.ToUpperInvariant() };
    }

    private static IEnumerable<object> ComUsuario(Func<Usuario, object> dependente)
    {
        var usuario = UsuarioDeExemplo();
        return [usuario, dependente(usuario)];
    }
}

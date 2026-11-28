using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Infrastructure.Identidade;

/// <summary>
/// As contas da equipe pelo ASP.NET Core Identity. Tudo roda dentro do tenant da requisição: as buscas
/// passam pelo filtro de tenant e pela RLS, então só enxergam o estabelecimento atual.
/// Os logs de segurança levam só ids, nunca e-mail ou senha.
/// </summary>
internal sealed partial class ContasDaEquipe(
    UserManager<Usuario> usuarios, SignInManager<Usuario> acesso, ITenantContext tenant, TimeProvider relogio, ILoggerFactory logs) : IContasDaEquipe
{
    private readonly ILogger _log = logs.CreateLogger(LogDeSeguranca.Categoria);

    private Guid? TenantId => tenant.Atual?.Id;

    public async Task<ResultadoDoLogin> EntrarAsync(string email, string senha, bool manterConectada, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null)
        {
            LoginRecusado(_log, null, TenantId);
            return ResultadoDoLogin.Recusado;
        }

        // Primeiro a senha (conta o erro para o bloqueio), depois a confirmação do e-mail. O RequireConfirmedEmail do
        // Identity recusaria antes de olhar a senha e contaria a quem não sabe a senha que a conta existe (spec 037, R6).
        var resultado = await acesso.CheckPasswordSignInAsync(usuario, senha, lockoutOnFailure: true);
        if (resultado.Succeeded && !usuario.EmailConfirmed)
        {
            LoginSemConfirmacao(_log, usuario.Id, TenantId);
            return ResultadoDoLogin.EmailNaoConfirmado;
        }

        if (resultado.Succeeded)
        {
            await acesso.SignInAsync(usuario, manterConectada);
            LoginComSucesso(_log, usuario.Id, TenantId);
            return ResultadoDoLogin.Sucesso;
        }

        if (resultado.IsLockedOut)
        {
            ContaBloqueada(_log, usuario.Id, TenantId);
            return ResultadoDoLogin.Bloqueado;
        }

        LoginRecusado(_log, usuario.Id, TenantId);
        return ResultadoDoLogin.Recusado;
    }

    public Task SairAsync() => acesso.SignOutAsync();

    public async Task<PedidoDeRecuperacao?> PedirRecuperacaoAsync(string email, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.FindByEmailAsync(email);
        RecuperacaoPedida(_log, usuario?.Id, TenantId);
        if (usuario?.Email is null)
            return null;

        return new PedidoDeRecuperacao(usuario.Id, usuario.Email, await usuarios.GeneratePasswordResetTokenAsync(usuario));
    }

    public async Task<ResultadoDaRedefinicao> RedefinirSenhaAsync(Guid usuarioId, string token, string novaSenha, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null)
            return ResultadoDaRedefinicao.LinkInvalido;

        // Troca a senha e o carimbo de segurança: os outros links e as outras sessões deixam de valer.
        var resultado = await usuarios.ResetPasswordAsync(usuario, token, novaSenha);
        if (!resultado.Succeeded)
        {
            var codigos = resultado.Errors.Select(e => e.Code).ToHashSet();
            if (codigos.Contains(nameof(IdentityErrorDescriber.InvalidToken)))
                return ResultadoDaRedefinicao.LinkInvalido;
            return codigos.Contains(SenhaDiferenteDoEmail.Codigo) ? ResultadoDaRedefinicao.SenhaIgualAoEmail : ResultadoDaRedefinicao.SenhaCurta;
        }

        // Quem acabou de provar que é dona do e-mail não precisa esperar o fim de um bloqueio, e o e-mail fica
        // confirmado: o link de recuperação só chega a quem lê aquela caixa de entrada (spec 037, R7).
        await usuarios.SetLockoutEndDateAsync(usuario, null);
        await usuarios.ResetAccessFailedCountAsync(usuario);
        if (!usuario.EmailConfirmed)
        {
            usuario.EmailConfirmed = true;
            await usuarios.UpdateAsync(usuario);
        }

        SenhaRedefinida(_log, usuario.Id, TenantId);
        return ResultadoDaRedefinicao.Sucesso;
    }

    public async Task<PedidoDeConfirmacao?> PedirConfirmacaoAsync(string email, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario?.Email is null || usuario.EmailConfirmed)
            return null;

        var agora = relogio.GetUtcNow();
        if (usuario.ConfirmacaoDeEmailEnviadaEm is { } enviadaEm && agora - enviadaEm < EmailDeConfirmacao.IntervaloEntreEnvios)
            return null;

        usuario.RegistrarEnvioDaConfirmacao(agora);
        await usuarios.UpdateAsync(usuario);
        return new PedidoDeConfirmacao(usuario.Id, usuario.Email, usuario.Nome, await usuarios.GenerateEmailConfirmationTokenAsync(usuario));
    }

    public async Task<bool> ConfirmarEmailAsync(Guid usuarioId, string token, CancellationToken cancellationToken)
    {
        // Busca isolada: o link de outro estabelecimento não acha a conta (filtro de tenant e RLS).
        var usuario = await usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null)
            return false;

        var confirmado = (await usuarios.ConfirmEmailAsync(usuario, token)).Succeeded;
        if (confirmado)
            EmailConfirmado(_log, usuario.Id, TenantId);
        return confirmado;
    }

    public async Task<bool> SessaoValidaAsync(Guid usuarioId, string carimbo, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId.ToString());
        var valida = usuario is not null && usuario.SecurityStamp == carimbo;
        if (!valida)
            SessaoEncerrada(_log, usuarioId, TenantId);
        return valida;
    }

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "Login com sucesso. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void LoginComSucesso(ILogger log, Guid usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Warning, Message = "Login recusado. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void LoginRecusado(ILogger log, Guid? usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Warning, Message = "Conta bloqueada por tentativas erradas. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void ContaBloqueada(ILogger log, Guid usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1006, Level = LogLevel.Information, Message = "Recuperação de senha pedida. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void RecuperacaoPedida(ILogger log, Guid? usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1007, Level = LogLevel.Information, Message = "Senha redefinida. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void SenhaRedefinida(ILogger log, Guid usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1008, Level = LogLevel.Information, Message = "Sessão encerrada: carimbo de segurança mudou. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void SessaoEncerrada(ILogger log, Guid usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1010, Level = LogLevel.Information, Message = "E-mail confirmado. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void EmailConfirmado(ILogger log, Guid usuarioId, Guid? tenantId);

    [LoggerMessage(EventId = 1011, Level = LogLevel.Warning, Message = "Login recusado: e-mail não confirmado. Usuário {UsuarioId}, tenant {TenantId}")]
    private static partial void LoginSemConfirmacao(ILogger log, Guid usuarioId, Guid? tenantId);
}

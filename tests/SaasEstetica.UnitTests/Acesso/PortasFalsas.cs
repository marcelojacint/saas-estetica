using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.UnitTests.Acesso;

internal sealed class ContasFalsas : IContasDaEquipe
{
    public ResultadoDoLogin ResultadoDoLogin { get; set; } = ResultadoDoLogin.Sucesso;
    public PedidoDeRecuperacao? Pedido { get; set; }
    public ResultadoDaRedefinicao ResultadoDaRedefinicao { get; set; } = ResultadoDaRedefinicao.Sucesso;
    public PedidoDeConfirmacao? Confirmacao { get; set; }
    public bool LinkDeConfirmacaoValido { get; set; } = true;
    public List<string> Chamadas { get; } = [];

    public Task<ResultadoDoLogin> EntrarAsync(string email, string senha, bool manterConectada, CancellationToken cancellationToken)
    {
        Chamadas.Add($"entrar {email} {manterConectada}");
        return Task.FromResult(ResultadoDoLogin);
    }

    public Task SairAsync()
    {
        Chamadas.Add("sair");
        return Task.CompletedTask;
    }

    public Task<PedidoDeRecuperacao?> PedirRecuperacaoAsync(string email, CancellationToken cancellationToken)
    {
        Chamadas.Add($"recuperar {email}");
        return Task.FromResult(Pedido);
    }

    public Task<ResultadoDaRedefinicao> RedefinirSenhaAsync(Guid usuarioId, string token, string novaSenha, CancellationToken cancellationToken)
    {
        Chamadas.Add($"redefinir {usuarioId} {token}");
        return Task.FromResult(ResultadoDaRedefinicao);
    }

    public Task<bool> SessaoValidaAsync(Guid usuarioId, string carimbo, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<PedidoDeConfirmacao?> PedirConfirmacaoAsync(string email, CancellationToken cancellationToken)
    {
        Chamadas.Add($"confirmar {email}");
        return Task.FromResult(Confirmacao);
    }

    public Task<bool> ConfirmarEmailAsync(Guid usuarioId, string token, CancellationToken cancellationToken)
    {
        Chamadas.Add($"confirmar-email {usuarioId} {token}");
        return Task.FromResult(LinkDeConfirmacaoValido);
    }
}

internal sealed class EmailsFalsos : IEnvioDeEmail
{
    public List<(string Para, string Assunto, string Texto)> Enviados { get; } = [];

    public bool ForaDoAr { get; set; }

    public Task EnviarAsync(string para, string assunto, string texto, CancellationToken cancellationToken)
    {
        if (ForaDoAr)
            throw new FalhaNoEnvioDeEmailException("SMTP fora do ar (teste).", new IOException("Conexão recusada."));
        Enviados.Add((para, assunto, texto));
        return Task.CompletedTask;
    }
}

internal sealed class EnderecosFalsos : IEnderecosDoProduto
{
    public string NovaSenha(string slug, Guid usuarioId, string token) => $"https://exemplo/{slug}/painel/nova-senha?usuario={usuarioId}&token={token}";

    public string ConfirmarEmail(string slug, Guid usuarioId, string token) => $"https://exemplo/{slug}/painel/confirmar-email?usuario={usuarioId}&token={token}";
}

internal sealed class TenantFalso(string slug = "studio-bella", string nome = "Studio Bella") : ITenantContext
{
    public TenantAtual? Atual { get; } = new(Guid.CreateVersion7(), slug, nome, StatusDoTenant.Ativo, Tenant.FusoPadrao);

    public bool AcessoDaPlataforma => false;
}

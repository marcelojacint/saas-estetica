using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaasEstetica.Application.Acesso;

namespace SaasEstetica.Infrastructure.Identidade;

/// <summary>Validade própria para o link de confirmação (48 horas); o de recuperação de senha continua com 1 hora.</summary>
public sealed class OpcoesDaConfirmacaoDeEmail : DataProtectionTokenProviderOptions
{
    public OpcoesDaConfirmacaoDeEmail()
    {
        Name = ConfirmacaoDeEmailTokenProvider.Nome;
        TokenLifespan = EmailDeConfirmacao.Validade;
    }
}

/// <summary>Token do link de confirmação do e-mail (spec 037, R6): assinado, com o Id da conta e o carimbo de segurança.</summary>
internal sealed class ConfirmacaoDeEmailTokenProvider(
    IDataProtectionProvider protecao, IOptions<OpcoesDaConfirmacaoDeEmail> opcoes, ILogger<DataProtectorTokenProvider<Usuario>> log)
    : DataProtectorTokenProvider<Usuario>(protecao, opcoes, log)
{
    public const string Nome = "ConfirmacaoDeEmail";
}

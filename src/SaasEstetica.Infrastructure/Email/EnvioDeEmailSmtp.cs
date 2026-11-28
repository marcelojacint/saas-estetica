using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SaasEstetica.Application.Acesso;

namespace SaasEstetica.Infrastructure.Email;

/// <summary>Seção "Smtp" do appsettings. Usuário e senha vêm dos segredos do ambiente, nunca do repositório.</summary>
public sealed class SmtpOptions
{
    public const string Secao = "Smtp";

    public string Servidor { get; set; } = "";

    public int Porta { get; set; } = 587;

    public string Remetente { get; set; } = "";

    public string? Usuario { get; set; }

    public string? Senha { get; set; }
}

/// <summary>Envia na hora, pelo SMTP configurado (Mailpit em desenvolvimento). A fila com novas tentativas é do E11-01.</summary>
internal sealed class EnvioDeEmailSmtp(IOptions<SmtpOptions> opcoes) : IEnvioDeEmail
{
    public async Task EnviarAsync(string para, string assunto, string texto, CancellationToken cancellationToken)
    {
        var smtp = opcoes.Value;
        using var mensagem = new MimeMessage();
        mensagem.From.Add(MailboxAddress.Parse(smtp.Remetente));
        mensagem.To.Add(MailboxAddress.Parse(para));
        mensagem.Subject = assunto;
        mensagem.Body = new TextPart("plain") { Text = texto };

        using var cliente = new SmtpClient();
        await cliente.ConnectAsync(smtp.Servidor, smtp.Porta, SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
        if (!string.IsNullOrEmpty(smtp.Usuario))
            await cliente.AuthenticateAsync(smtp.Usuario, smtp.Senha ?? "", cancellationToken);
        await cliente.SendAsync(mensagem, cancellationToken);
        await cliente.DisconnectAsync(quit: true, cancellationToken);
    }
}

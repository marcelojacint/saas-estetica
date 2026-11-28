using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Email;

/// <summary>Spec 037, R9: SMTP fora do ar vira FalhaNoEnvioDeEmailException, que o cadastro sabe tratar.</summary>
public class EnvioDeEmailSmtpTests
{
    [Fact]
    public async Task Smtp_fora_do_ar_vira_falha_no_envio()
    {
        var envio = Envio(PortaFechada());

        var falha = await Assert.ThrowsAsync<FalhaNoEnvioDeEmailException>(() =>
            envio.EnviarAsync("dona@exemplo.com", "Assunto", "Texto", CancellationToken.None));

        Assert.IsType<SocketException>(falha.InnerException, exactMatch: false);
    }

    [Fact]
    public async Task Cancelamento_nao_vira_falha_no_envio()
    {
        var envio = Envio(PortaFechada());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            envio.EnviarAsync("dona@exemplo.com", "Assunto", "Texto", new CancellationToken(canceled: true)));
    }

    private static IEnvioDeEmail Envio(int porta)
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SaasEstetica"] = "Server=127.0.0.1;Database=email",
                ["Smtp:Servidor"] = "127.0.0.1",
                ["Smtp:Porta"] = porta.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Smtp:Remetente"] = "nao-responda@exemplo.com",
            })
            .Build();
        var servicos = new ServiceCollection()
            .AddLogging()
            .AddScoped<ITenantContext>(_ => new TenantFixo())
            .AddInfraestrutura(configuracao)
            .BuildServiceProvider();
        return servicos.GetRequiredService<IEnvioDeEmail>();
    }

    // Uma porta que acabou de ficar livre: ninguém escuta nela, e a conexão é recusada na hora.
    private static int PortaFechada()
    {
        using var ouvinte = new TcpListener(IPAddress.Loopback, 0);
        ouvinte.Start();
        var porta = ((IPEndPoint)ouvinte.LocalEndpoint).Port;
        ouvinte.Stop();
        return porta;
    }
}

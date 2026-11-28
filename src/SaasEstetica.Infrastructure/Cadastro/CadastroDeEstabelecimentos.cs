using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Cadastro;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Assinaturas;
using SaasEstetica.Domain.Documentos;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Identidade;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.Infrastructure.Cadastro;

/// <summary>
/// Grava o cadastro público numa transação só (spec 037, R1 e R2). O tenant é o estabelecimento que está
/// nascendo: o Id sai da aplicação, e a gravação roda num escopo de DI próprio, que define esse tenant antes
/// de abrir a conexão. Assim valem as três barreiras de isolamento, e a requisição do cadastro continua sem tenant.
/// </summary>
internal sealed partial class CadastroDeEstabelecimentos(IServiceScopeFactory escopos, TimeProvider relogio, ILoggerFactory logs)
    : ICadastroDeEstabelecimentos
{
    private readonly ILogger _log = logs.CreateLogger(LogDeSeguranca.Categoria);

    public async Task<ResultadoDoCadastro> CadastrarAsync(NovoEstabelecimento novo, CancellationToken cancellationToken)
    {
        var tenant = new Tenant(novo.Endereco, novo.NomeDoEstabelecimento);
        await using var escopo = escopos.CreateAsyncScope();
        var servicos = escopo.ServiceProvider;
        servicos.GetRequiredService<IDefinicaoDoTenant>().Definir(new TenantAtual(tenant.Id, tenant.Slug, tenant.Nome, tenant.Status, tenant.Fuso));
        var contexto = servicos.GetRequiredService<SaasEsteticaDbContext>();
        var usuarios = servicos.GetRequiredService<UserManager<Usuario>>();

        var agora = relogio.GetUtcNow();
        var dona = new Usuario(novo.Email, novo.NomeDaDona, Papel.Dono) { PhoneNumber = novo.Celular };
        dona.RegistrarEnvioDaConfirmacao(agora);

        // Senha fora da regra não chega a abrir a transação.
        if (await SenhaRecusada(usuarios, dona, novo.Senha) is { } recusa)
            return new ResultadoDoCadastro(recusa);

        // Sem commit, o DisposeAsync da transação desfaz tudo.
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancellationToken);
        contexto.Tenants.Add(tenant);
        try
        {
            await contexto.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException erro) when (EnderecoRepetido(erro))
        {
            // Outro cadastro levou o endereço entre a conferência e a gravação (R3).
            return new ResultadoDoCadastro(SituacaoDoCadastro.EnderecoEmUso);
        }

        var criacao = await usuarios.CreateAsync(dona, novo.Senha);
        if (!criacao.Succeeded)
            throw new InvalidOperationException($"A conta da dona não foi criada: {string.Join(", ", criacao.Errors.Select(e => e.Code))}.");

        contexto.Add(Assinatura.IniciarTeste(agora));
        contexto.AddRange(novo.Documentos.Select(d => new AceiteDeDocumento(dona.Id, d.Documento, d.Versao, agora)));
        await contexto.SaveChangesAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);

        EstabelecimentoCadastrado(_log, tenant.Id, dona.Id);
        var token = await usuarios.GenerateEmailConfirmationTokenAsync(dona);
        return new ResultadoDoCadastro(SituacaoDoCadastro.Criado, new PedidoDeConfirmacao(dona.Id, novo.Email, novo.NomeDaDona, token));
    }

    private static async Task<SituacaoDoCadastro?> SenhaRecusada(UserManager<Usuario> usuarios, Usuario dona, string senha)
    {
        foreach (var validador in usuarios.PasswordValidators)
        {
            var resultado = await validador.ValidateAsync(usuarios, dona, senha);
            if (!resultado.Succeeded)
                return resultado.Errors.Any(e => e.Code == SenhaDiferenteDoEmail.Codigo) ? SituacaoDoCadastro.SenhaIgualAoEmail : SituacaoDoCadastro.SenhaCurta;
        }

        return null;
    }

    // 2601: índice único; 2627: restrição única. Só o índice do endereço vira "endereço em uso".
    private static bool EnderecoRepetido(DbUpdateException erro) =>
        erro.InnerException is SqlException { Number: 2601 or 2627 } sql && sql.Message.Contains("IX_Tenants_Slug", StringComparison.Ordinal);

    [LoggerMessage(EventId = 1009, Level = LogLevel.Information, Message = "Estabelecimento cadastrado. Tenant {TenantId}, usuário {UsuarioId}")]
    private static partial void EstabelecimentoCadastrado(ILogger log, Guid tenantId, Guid usuarioId);
}

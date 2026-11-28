using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Web.Tenancy;

/// <summary>
/// ITenantContext e IAcessoDaPlataforma das requisições web, preenchido pelo ResolucaoDeTenantFilter
/// (ou pelo cadastro, no escopo próprio dele, como IDefinicaoDoTenant).
/// </summary>
public sealed partial class TenantDaRequisicao(ILoggerFactory logs) : ITenantContext, IAcessoDaPlataforma, IDefinicaoDoTenant
{
    private readonly ILogger _logDeSeguranca = logs.CreateLogger(LogDeSeguranca.Categoria);
    private bool _naAreaDaPlataforma;
    private string? _usuarioDaPlataforma;

    public TenantAtual? Atual { get; private set; }

    public bool AcessoDaPlataforma { get; private set; }

    /// <summary>Uma vez por requisição. Trocar o tenant no meio do caminho é tratado como falha de segurança.</summary>
    public void Definir(TenantAtual tenant) =>
        Atual = Atual is null ? tenant : throw new InvalidOperationException("O tenant desta requisição já foi definido.");

    /// <summary>Marca a requisição como da área Plataforma. Não liga o acesso: isso só com <see cref="Habilitar"/>.</summary>
    public void EntrarNaAreaDaPlataforma(string? usuario)
    {
        _naAreaDaPlataforma = true;
        _usuarioDaPlataforma = usuario;
    }

    public void Habilitar(string motivo)
    {
        if (!_naAreaDaPlataforma)
            throw new ViolacaoDeIsolamentoException("Acesso da plataforma pedido fora da área Plataforma.");

        if (string.IsNullOrWhiteSpace(motivo))
            throw new ArgumentException("Informe o motivo do acesso da plataforma.", nameof(motivo));

        // A trilha de auditoria em banco chega no card E12-04; até lá, o registro fica no log de segurança.
        RegistrarAcesso(_logDeSeguranca, _usuarioDaPlataforma ?? "(sem usuário)", motivo);
        AcessoDaPlataforma = true;
    }

    [LoggerMessage(EventId = LogDeSeguranca.AcessoDaPlataforma, Level = LogLevel.Warning,
        Message = "Acesso da plataforma a todos os tenants habilitado por {Usuario}. Motivo: {Motivo}")]
    private static partial void RegistrarAcesso(ILogger log, string usuario, string motivo);
}

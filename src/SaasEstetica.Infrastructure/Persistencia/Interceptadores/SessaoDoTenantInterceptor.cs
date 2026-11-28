using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SaasEstetica.Infrastructure.Persistencia.Interceptadores;

/// <summary>
/// Terceira barreira de isolamento (docs/arquitetura.md, seção 3.3). Ao abrir a conexão, grava na sessão do
/// SQL Server o tenant da requisição (ou a flag da Plataforma), e a política de Row-Level Security filtra e
/// bloqueia as linhas de outros tenants. As chaves ficam read_only: ninguém troca o tenant no meio da sessão.
/// Sem tenant e sem acesso da Plataforma, nada é gravado e a RLS não mostra nenhuma linha.
/// O pool de conexões zera a sessão (sp_reset_connection) antes de reaproveitar a conexão.
/// </summary>
public sealed class SessaoDoTenantInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var comando = ComandoDaSessao(connection, eventData.Context as SaasEsteticaDbContext);
        comando?.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var comando = ComandoDaSessao(connection, eventData.Context as SaasEsteticaDbContext);
        if (comando is not null)
            await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DbCommand? ComandoDaSessao(DbConnection conexao, SaasEsteticaDbContext? contexto)
    {
        if (contexto is null)
            return null;

        if (contexto.TenantIdAtual is { } tenantId)
            return Comando(conexao, "TenantId", tenantId);

        if (contexto.AcessoDaPlataforma)
            return Comando(conexao, "Plataforma", true);

        return null;
    }

    private static DbCommand Comando(DbConnection conexao, string chave, object valor)
    {
        var comando = conexao.CreateCommand();
        comando.CommandText = "EXEC sp_set_session_context @key = @chave, @value = @valor, @read_only = 1;";
        Parametro(comando, "@chave", chave);
        Parametro(comando, "@valor", valor);
        return comando;
    }

    private static void Parametro(DbCommand comando, string nome, object valor)
    {
        var parametro = comando.CreateParameter();
        parametro.ParameterName = nome;
        parametro.Value = valor;
        comando.Parameters.Add(parametro);
    }
}

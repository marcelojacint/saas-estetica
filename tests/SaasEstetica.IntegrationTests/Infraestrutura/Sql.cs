using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>SQL direto no banco de teste, sem passar pelo EF.</summary>
public static class Sql
{
    /// <summary>Executa um script com lotes separados por GO, como o sqlcmd (o SqlClient não entende GO).</summary>
    public static async Task Executar(string banco, string script)
    {
        var lotes = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(lote => !string.IsNullOrWhiteSpace(lote));

        await using var conexao = new SqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = conexao.CreateCommand();
        foreach (var lote in lotes)
        {
            comando.CommandText = lote;
            await comando.ExecuteNonQueryAsync();
        }
    }

    public static async Task<object?> Escalar(string banco, string sql)
    {
        await using var conexao = new SqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = new SqlCommand(sql, conexao);
        return await comando.ExecuteScalarAsync();
    }

    public static async Task CriarBancoVazio(string banco)
    {
        var nome = new SqlConnectionStringBuilder(banco).InitialCatalog;
        await Executar(new SqlConnectionStringBuilder(banco) { InitialCatalog = "master" }.ConnectionString, $"CREATE DATABASE [{nome}]");
    }

    public static string RaizDoRepositorio()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            if (File.Exists(Path.Join(pasta.FullName, "SaasEstetica.slnx")))
                return pasta.FullName;
        }

        throw new InvalidOperationException("SaasEstetica.slnx não encontrado acima da pasta dos testes.");
    }
}

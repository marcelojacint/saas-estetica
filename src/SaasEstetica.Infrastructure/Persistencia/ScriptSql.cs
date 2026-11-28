namespace SaasEstetica.Infrastructure.Persistencia;

/// <summary>
/// Lê os scripts de database/, embutidos no assembly, para as migrations aplicarem com migrationBuilder.Sql.
/// </summary>
public static class ScriptSql
{
    /// <summary>Lê um script de database/ pronto para o migrationBuilder.Sql.</summary>
    /// <param name="caminho">Caminho dentro de database/, por exemplo "seguranca/schema.sql".</param>
    /// <returns>
    /// O script dentro de EXEC(N'...'). O script idempotente das migrations põe cada comando num
    /// IF ... BEGIN ... END, e ali CREATE SCHEMA, PROCEDURE, FUNCTION e SECURITY POLICY não podem
    /// aparecer direto: precisam estar sozinhos no lote.
    /// </returns>
    public static string Ler(string caminho)
    {
        var assembly = typeof(ScriptSql).Assembly;
        var nome = $"database/{caminho}";
        var recurso = assembly.GetManifestResourceNames().SingleOrDefault(r => r.Replace('\\', '/') == nome)
            ?? throw new InvalidOperationException($"O script {nome} não está embutido no assembly da Infrastructure.");

        using var leitor = new StreamReader(assembly.GetManifestResourceStream(recurso)!);
        return $"EXEC(N'{leitor.ReadToEnd().Replace("'", "''")}');";
    }
}

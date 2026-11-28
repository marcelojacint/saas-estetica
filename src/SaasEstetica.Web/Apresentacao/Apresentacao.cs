using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace SaasEstetica.Web.Apresentacao;

/// <summary>Nome, logo e cor do estabelecimento que o layout público mostra.</summary>
public sealed record IdentidadeVisual(string Nome, string? LogoUrl, CorDaMarca Cor)
{
    public const string ChaveViewData = nameof(IdentidadeVisual);

    /// <summary>Letra que aparece no lugar do logo quando o estabelecimento ainda não enviou um.</summary>
    public string Inicial => string.IsNullOrWhiteSpace(Nome) ? "?" : Nome.Trim()[..1].ToUpperInvariant();
}

/// <summary>Conteúdo do componente de estado vazio (_EstadoVazio).</summary>
public sealed record EstadoVazio(string Icone, string Titulo, string Texto, string? AcaoTexto = null, string? AcaoUrl = null);

public sealed record ItemDeMenu(string Id, string Texto, string Url);

/// <summary>Itens do menu do painel. O Id é também o nome do ícone.</summary>
public static class MenuDoPainel
{
    public const string ChaveViewData = "MenuAtivo";

    /// <summary>Os primeiros itens vão no menu inferior do celular; o resto fica em "Mais".</summary>
    public const int ItensNoMenuInferior = 4;

    // Cada card que criar uma dessas páginas troca o "#" pela rota dela.
    public static IReadOnlyList<ItemDeMenu> Itens { get; } =
    [
        new("inicio", "Início", "/painel"),
        new("agenda", "Agenda", "#"),
        new("clientes", "Clientes", "#"),
        new("servicos", "Serviços", "#"),
        new("equipe", "Equipe", "#"),
        new("relatorios", "Relatórios", "#"),
        new("configuracoes", "Configurações", "#"),
        new("assinatura", "Assinatura", "#"),
    ];
}

public enum TipoAviso
{
    Sucesso,
    Informacao,
    Alerta,
    Erro,
}

/// <summary>Mensagem curta mostrada no topo da tela depois de uma ação (toast).</summary>
public sealed record Aviso(TipoAviso Tipo, string Texto)
{
    /// <summary>Só o erro interrompe o leitor de tela (role="alert"); os outros esperam a vez (role="status").</summary>
    public bool Interrompe => Tipo == TipoAviso.Erro;
}

/// <summary>
/// Guarda os avisos no TempData, para que sobrevivam a um redirect (POST → redirect → GET).
/// Notificações do Resultado que não são de um campo específico viram aviso de erro.
/// </summary>
public static class Avisos
{
    private const string Chave = "avisos";

    public static void Avisar(this Controller controller, TipoAviso tipo, string texto) =>
        controller.TempData.Avisar(tipo, texto);

    public static void Avisar(this ITempDataDictionary tempData, TipoAviso tipo, string texto)
    {
        var avisos = Desserializar(tempData.Peek(Chave) as string);
        avisos.Add(new Aviso(tipo, texto));
        tempData[Chave] = JsonSerializer.Serialize(avisos);
    }

    /// <summary>Lê e consome os avisos: cada um aparece uma vez.</summary>
    public static IReadOnlyList<Aviso> LerAvisos(this ITempDataDictionary tempData) =>
        Desserializar(tempData[Chave] as string);

    private static List<Aviso> Desserializar(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<Aviso>>(json) ?? [];
}

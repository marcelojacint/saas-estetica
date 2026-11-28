namespace SaasEstetica.Web.Configuracao;

/// <summary>Seção "Produto" do appsettings. O nome é provisório (PRD, seção 13) e só existe aqui.</summary>
public sealed class ProdutoOptions
{
    public const string Secao = "Produto";

    public string Nome { get; set; } = "";

    /// <summary>Endereço público da aplicação, para links enviados por e-mail (ex.: https://app.agendabela.com.br).</summary>
    public string UrlBase { get; set; } = "";
}

using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure;
using SaasEstetica.Web.Acesso;
using SaasEstetica.Web.Autorizacao;
using SaasEstetica.Web.Configuracao;
using SaasEstetica.Web.Tenancy;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<ResolucaoDeTenantFilter>();
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); // todo POST precisa do token antiforgery
});
builder.Services.AddRouting(o => o.ConstraintMap[SlugRouteConstraint.Nome] = typeof(SlugRouteConstraint));
builder.Services.AddScoped<TenantDaRequisicao>();
builder.Services.AddScoped<ITenantContext>(provider => provider.GetRequiredService<TenantDaRequisicao>());
builder.Services.AddScoped<IAcessoDaPlataforma>(provider => provider.GetRequiredService<TenantDaRequisicao>());
builder.Services.AddScoped<IDefinicaoDoTenant>(provider => provider.GetRequiredService<TenantDaRequisicao>());
builder.Services.AddScoped<IEnderecosDoProduto, EnderecosDoProduto>();
builder.Services.AddPoliticasDeAcesso();
builder.Services.AddLimiteDeCadastros(builder.Configuration);

// Login da equipe (spec 040): cookie do Identity. O painel não sabe o estabelecimento antes do login,
// por isso quem não entrou vai para /entrar, que pergunta o endereço.
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "saasestetica.sessao";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.LoginPath = "/entrar";
    o.AccessDeniedPath = "/erro/403";
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.SlidingExpiration = true;

    // O validador de carimbo do Identity roda antes de o tenant existir e não acharia o usuário (filtro e RLS).
    // A conferência do carimbo é feita no ResolucaoDeTenantFilter, já dentro do estabelecimento.
    o.Events.OnValidatePrincipal = _ => Task.CompletedTask;
});
// Acentos saem como texto no HTML ("Não", não "N&#xE3;o"). <, >, & e aspas continuam escapados.
builder.Services.AddWebEncoders(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.Configure<ProdutoOptions>(builder.Configuration.GetSection(ProdutoOptions.Secao));
builder.Services.AddInfraestrutura(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/erro/{0}");
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

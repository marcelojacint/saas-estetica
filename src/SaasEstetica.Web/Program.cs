using System.Text.Encodings.Web;
using System.Text.Unicode;
using SaasEstetica.Infrastructure;
using SaasEstetica.Web.Configuracao;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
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

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using NToastNotify;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de dados ----------
// A ligacao vem da configuracao, e em producao de uma variavel de ambiente.
// O DATABASE_URL e o nome que o Render usa quando se liga a base ao servico.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? builder.Configuration["DATABASE_URL"];

builder.Services.AddDbContext<DataContext>(options =>
    options.UseNpgsql(LigacaoABase.Normalizar(connectionString)));

// ---------- Identity ----------
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // Nao ha servico de email configurado: o IEmailSender por omissao do
    // Identity nao envia nada. Exigir confirmacao deixava os utilizadores
    // sem forma de activar a conta. Voltar a true assim que houver SMTP.
    options.SignIn.RequireConfirmedAccount = false;

    // Politica de passwords.
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;

    // Bloqueio temporario depois de varias tentativas falhadas, para travar
    // ataques de forca bruta a passwords.
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<DataContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();

// ---------- MVC, Razor Pages e notificacoes ----------
// AddMvc() cobre controllers com vistas e Razor Pages (usadas pelo Identity).
builder.Services.AddMvc()
    .AddNToastNotifyToastr(new ToastrOptions
    {
        ProgressBar = false,
        PositionClass = ToastPositions.BottomCenter
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(opcoes =>
    {
        // As mensagens de validacao vao ao mesmo ficheiro que as vistas,
        // em vez de cada modelo ter o seu.
        opcoes.DataAnnotationLocalizerProvider = (tipo, fabrica) =>
            fabrica.Create(typeof(MyBiome.Textos));
    });

// Sugestao de fotografias de plantas (Wikimedia Commons). O tempo limite
// e curto de proposito: se a Wikimedia estiver lenta, o backoffice nao fica
// a espera dela.
builder.Services.AddHttpClient("wikimedia", cliente =>
{
    cliente.Timeout = TimeSpan.FromSeconds(12);
});
builder.Services.AddMemoryCache();
builder.Services.AddScoped<PlantPhotoFinder>();
builder.Services.AddScoped<PhotoLibrary>();
builder.Services.AddScoped<Descontos>();

// O assistente da loja. Nao ha modelo de linguagem nenhum por tras: le a
// base de dados e responde com o que la esta, ou diz que nao sabe.
builder.Services.AddScoped<MyBiome.Infrastructure.Conversa.Assistente>();

builder.Services.AddLocalization(opcoes => opcoes.ResourcesPath = "Resources");

// Quem pode escrever no blog: toda a gente que tenha um papel na casa e nao
// seja so cliente. Escrito como politica e nao como lista de papeis para que
// um papel novo (Editor, por exemplo) entre sozinho, sem se mexer aqui.
builder.Services.AddAuthorization(opcoes =>
{
    opcoes.AddPolicy("EscreverNoBlog", politica =>
        politica.RequireAuthenticatedUser()
                .RequireAssertion(contexto =>
                    contexto.User.Claims.Any(c =>
                        c.Type == System.Security.Claims.ClaimTypes.Role && c.Value != "Customer")));
});

// ---------- Sessao (carrinho de compras) ----------
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// ---------- Pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// Duas linguas, ingles por omissao. A escolha fica num cookie, por isso
// aguenta entre visitas e nao suja os enderecos.
//
// A cultura ia a boleia da maquina onde o site corria: o carrinho escrevia
// 44,00 numa pagina cujo JSON respondia 44.00, trocando a virgula pelo ponto
// a meio da compra. Fixada aqui, os numeros e as datas sao sempre os mesmos.
var culturas = new List<System.Globalization.CultureInfo>
{
    new System.Globalization.CultureInfo("en-GB"),
    new System.Globalization.CultureInfo("pt-PT")
};

var opcoesDeLingua = new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("en-GB"),
    SupportedCultures = culturas,
    SupportedUICultures = culturas
};

// Fica so o cookie. Sem isto, o Accept-Language do browser mandava: quem
// tem o telemovel em portugues nunca via o site em ingles, mesmo depois de
// o escolher, e o botao parecia nao fazer nada.
opcoesDeLingua.RequestCultureProviders.Clear();
opcoesDeLingua.RequestCultureProviders.Add(
    new Microsoft.AspNetCore.Localization.CookieRequestCultureProvider());

app.UseRequestLocalization(opcoesDeLingua);

// Atras do proxy do Render o pedido chega em http, com o X-Forwarded-Proto a
// dizer que o cliente veio por https. Sem ler esse cabecalho, o
// UseHttpsRedirection via http, redireccionava para https, o proxy
// reencaminhava em http outra vez e a pagina entrava em ciclo.
//
// As listas de proxies de confianca sao esvaziadas de proposito: por omissao
// so o localhost e acreditado, e o proxy do Render nao tem endereco fixo. Em
// Render o unico caminho ate a aplicacao passa por esse proxy.
var cabecalhosDoProxy = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
cabecalhosDoProxy.KnownNetworks.Clear();
cabecalhosDoProxy.KnownProxies.Clear();
app.UseForwardedHeaders(cabecalhosDoProxy);

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// ---------- Dados iniciais ----------
using (var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<DataContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    await SeedData.SeedDatabase(context, userManager, roleManager, configuration, app.Environment.IsDevelopment());
}

app.Run();

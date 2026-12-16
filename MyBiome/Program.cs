using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using NToastNotify;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de dados ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(connectionString));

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
builder.Services.AddMvc().AddNToastNotifyToastr(new ToastrOptions
{
    ProgressBar = false,
    PositionClass = ToastPositions.BottomCenter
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

// O site e em ingles mas as paginas sairam na cultura da maquina: no
// servidor portugues o carrinho escrevia 44,00 e o JSON da mesma pagina
// respondia 44.00, trocando a virgula pelo ponto a meio da compra.
// Uma cultura fixa para toda a gente: mesmos numeros, mesmas datas.
var cultura = new System.Globalization.CultureInfo("en-GB");
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(cultura),
    SupportedCultures = new List<System.Globalization.CultureInfo> { cultura },
    SupportedUICultures = new List<System.Globalization.CultureInfo> { cultura }
});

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
    await SeedData.SeedDatabase(context, userManager, roleManager, configuration);
}

app.Run();

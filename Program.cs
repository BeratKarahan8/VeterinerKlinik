using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Guvenlik;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Servis kayıtları Build'den önce olmak zorunda.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// Son bakılan hayvan adı oturumda (sunucuda) durur, tarayıcıda yalnızca anahtar çerezi olur.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<ErisimServisi>();

// Üyelik sistemi. Ödevdeki admin parolası "sau" olduğu için minimum uzunluk 3.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<UygulamaDbContext>();

// Çerezle girişe ek olarak Bearer MCP anahtarı. İkisi de aynı kullanıcıyı temsil eder.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarHandler>("McpAnahtar", null)
    .AddPolicyScheme("CokluGiris", "CokluGiris", o =>
    {
        o.ForwardDefaultSelector = context =>
        {
            var baslik = context.Request.Headers.Authorization.ToString();
            if (baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return "McpAnahtar";
            return IdentityConstants.ApplicationScheme;
        };
    });

builder.Services.PostConfigure<AuthenticationOptions>(o =>
{
    o.DefaultAuthenticateScheme = "CokluGiris";
    o.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ReturnUrlParameter = "donusAdresi";
    // API ve MCP tarayıcıya yönlenmesin; 401/403 dönsün.
    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiVeyaMcp(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiVeyaMcp(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP sunucusu. Araçlar Mcp/KlinikAraclari.cs içindeki [McpServerTool] metotlarıdır.
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

using (var kapsam = app.Services.CreateScope())
{
    await BaslangicVerisi.YukleAsync(kapsam.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Sayılar her bilgisayarda 120,50 biçiminde okunsun.
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new List<CultureInfo> { turkce },
    SupportedUICultures = new List<CultureInfo> { turkce }
});

app.UseHttpsRedirection();
app.UseRouting();

// Sıra: önce kim olduğu, sonra yetkisi. Session, oturumu okuyan sayfalardan önce gelmeli.
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapStaticAssets();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static bool ApiVeyaMcp(PathString yol) =>
    yol.StartsWithSegments("/api") || yol.StartsWithSegments("/mcp");

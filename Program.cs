using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

var builder = WebApplication.CreateBuilder(args);

// ---- Servis kayıtları (Build'den önce olmak zorunda) ----

builder.Services.AddControllersWithViews();

// Veritabanı: SQLite, bağlantı bilgisi appsettings.json'da
builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

// Üyelik sistemi (Identity) ve roller
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    // Ödevde admin parolası "sau" istendiği için parola kurallarını gevşettik
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<UygulamaDbContext>();

// Giriş yapılmamışsa ve yetki yoksa hangi sayfalara gidileceği
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ReturnUrlParameter = "donusAdresi";
});

var app = builder.Build();

// ---- Başlangıç verisi: roller ve admin hesabı ----
using (var kapsam = app.Services.CreateScope())
{
    await BaslangicVerisi.YukleAsync(kapsam.ServiceProvider);
}

// ---- Pipeline (sıra önemli) ----

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Sayı ve tarihler her bilgisayarda Türkçe biçimde okunsun (120,50 gibi).
// Model binding'den önce çalışması lazım, o yüzden en başlarda.
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new List<CultureInfo> { turkce },
    SupportedUICultures = new List<CultureInfo> { turkce }
});

app.UseHttpsRedirection();
app.UseRouting();

// Önce kim olduğunu bul, sonra yetkisine bak
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

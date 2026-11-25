using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Uygulama ilk açıldığında veritabanını hazırlar:
// rolleri ve admin hesabını yoksa oluşturur.
public static class BaslangicVerisi
{
    public static async Task YukleAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<UygulamaDbContext>();
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

        // Bekleyen migration varsa uygula (veritabanı dosyası yoksa oluşturur)
        await db.Database.MigrateAsync();

        // Üç rolü sırayla kontrol et, eksik olanı ekle
        string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };
        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        // Ödevde istenen admin hesabı
        var adminEposta = "b241210103@sakarya.edu.tr";
        var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEposta);
        if (admin == null)
        {
            admin = new Kullanici
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Berat Karahan",
                EmailConfirmed = true
            };
            await kullaniciYoneticisi.CreateAsync(admin, "sau");
            await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Uygulama ilk açıldığında rolleri, demo hesapları ve örnek klinik verisini yazar.
public static class BaslangicVerisi
{
    public static async Task YukleAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<UygulamaDbContext>();
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

        await db.Database.MigrateAsync();

        string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };
        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        // Ödevde istenen admin hesabı.
        await KullaniciHazirla(kullaniciYoneticisi, "b241210103@sakarya.edu.tr", "Berat Karahan", "sau", Roller.Admin);
        var busra = await KullaniciHazirla(kullaniciYoneticisi, "busra.karakas@pati.local", "Büşra Karakaş", "Hekim123", Roller.Veteriner);
        var berat = await KullaniciHazirla(kullaniciYoneticisi, "berat.karahan@pati.local", "Berat Karahan", "Hekim123", Roller.Veteriner);
        var baran = await KullaniciHazirla(kullaniciYoneticisi, "baran.mizan@pati.local", "Baran Mizan", "Uye12345", Roller.Uye);

        if (await db.Klinikler.AnyAsync())
            return;

        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Arabacıalanı Mah. Serdivan / Sakarya",
            Telefon = "02641234567",
            Acilis = new TimeOnly(9, 0),
            Kapanis = new TimeOnly(18, 0)
        };
        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();

        var muayene = HizmetEkle(db, klinik.Id, "Muayene", "Genel sağlık kontrolü", 30, 500);
        var asi = HizmetEkle(db, klinik.Id, "Aşı", "Koruyucu aşı uygulaması", 20, 350);
        var kisir = HizmetEkle(db, klinik.Id, "Kısırlaştırma", "Cerrahi operasyon", 90, 2500);
        var dis = HizmetEkle(db, klinik.Id, "Diş temizliği", "Diş taşı temizliği", 45, 1200);
        var tiras = HizmetEkle(db, klinik.Id, "Tıraş ve bakım", "Tüy bakımı", 60, 800);
        await db.SaveChangesAsync();

        var hekimBusra = new Hekim
        {
            KlinikId = klinik.Id,
            KullaniciId = busra.Id,
            AdSoyad = "Büşra Karakaş",
            Uzmanlik = "Küçük hayvan",
            Hizmetler = new List<Hizmet> { muayene, asi, dis, tiras }
        };
        var hekimBerat = new Hekim
        {
            KlinikId = klinik.Id,
            KullaniciId = berat.Id,
            AdSoyad = "Berat Karahan",
            Uzmanlik = "Cerrahi",
            Hizmetler = new List<Hizmet> { muayene, kisir }
        };
        db.Hekimler.AddRange(hekimBusra, hekimBerat);
        await db.SaveChangesAsync();

        for (var gun = 1; gun <= 5; gun++)
            db.Musaitlikler.Add(new Musaitlik { HekimId = hekimBusra.Id, HaftaninGunu = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });
        db.Musaitlikler.Add(new Musaitlik { HekimId = hekimBusra.Id, HaftaninGunu = 6, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(14, 0) });
        db.Musaitlikler.Add(new Musaitlik { HekimId = hekimBerat.Id, HaftaninGunu = 2, Baslangic = new TimeOnly(13, 0), Bitis = new TimeOnly(18, 0) });
        db.Musaitlikler.Add(new Musaitlik { HekimId = hekimBerat.Id, HaftaninGunu = 4, Baslangic = new TimeOnly(13, 0), Bitis = new TimeOnly(18, 0) });

        var pamuk = new EvcilHayvan
        {
            SahipId = baran.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "British Shorthair",
            DogumTarihi = new DateOnly(2022, 4, 12),
            Kilo = 4.2m
        };
        db.Hayvanlar.Add(pamuk);
        await db.SaveChangesAsync();

        db.AsiKayitlari.Add(new AsiKaydi
        {
            HayvanId = pamuk.Id,
            AsiAdi = "Karma aşı",
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-6)),
            SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(12))
        });

        var gecmis = OncekiHaftaIci();
        db.Randevular.Add(new Randevu
        {
            HayvanId = pamuk.Id,
            HizmetId = muayene.Id,
            HekimId = hekimBusra.Id,
            Baslangic = gecmis.Date.AddHours(11),
            SureDakika = muayene.SureDakika,
            Ucret = muayene.Ucret,
            Durum = RandevuDurumu.Tamamlandi,
            MuayeneNotu = "Genel durum iyi. Kilo takibi önerildi."
        });

        var gelecek = SonrakiHaftaIci();
        db.Randevular.Add(new Randevu
        {
            HayvanId = pamuk.Id,
            HizmetId = muayene.Id,
            HekimId = hekimBusra.Id,
            Baslangic = gelecek.Date.AddHours(10),
            SureDakika = muayene.SureDakika,
            Ucret = muayene.Ucret,
            Durum = RandevuDurumu.Bekliyor
        });

        await db.SaveChangesAsync();
    }

    private static Hizmet HizmetEkle(UygulamaDbContext db, int klinikId, string ad, string aciklama, int sure, decimal ucret)
    {
        var hizmet = new Hizmet
        {
            KlinikId = klinikId,
            Ad = ad,
            Aciklama = aciklama,
            SureDakika = sure,
            Ucret = ucret
        };
        db.Hizmetler.Add(hizmet);
        return hizmet;
    }

    private static async Task<Kullanici> KullaniciHazirla(
        UserManager<Kullanici> yonetici, string eposta, string ad, string parola, string rol)
    {
        var varOlan = await yonetici.FindByEmailAsync(eposta);
        if (varOlan != null)
        {
            if (string.IsNullOrEmpty(varOlan.McpAnahtari))
            {
                varOlan.McpAnahtari = Guid.NewGuid().ToString("D");
                await yonetici.UpdateAsync(varOlan);
            }
            if (!await yonetici.IsInRoleAsync(varOlan, rol))
                await yonetici.AddToRoleAsync(varOlan, rol);
            return varOlan;
        }

        var yeni = new Kullanici
        {
            UserName = eposta,
            Email = eposta,
            AdSoyad = ad,
            EmailConfirmed = true,
            McpAnahtari = Guid.NewGuid().ToString("D")
        };
        var sonuc = await yonetici.CreateAsync(yeni, parola);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
        await yonetici.AddToRoleAsync(yeni, rol);
        return yeni;
    }

    private static DateTime SonrakiHaftaIci()
    {
        var gun = DateTime.Today.AddDays(1);
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            gun = gun.AddDays(1);
        return gun;
    }

    private static DateTime OncekiHaftaIci()
    {
        var gun = DateTime.Today.AddDays(-1);
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            gun = gun.AddDays(-1);
        return gun;
    }
}

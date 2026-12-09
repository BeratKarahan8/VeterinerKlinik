using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Models.Dtos;

namespace VeterinerKlinik.Services;

// Randevu kuralları burada. Sayfa, REST API ve MCP aracı hep bu sınıfı çağırır.
public class RandevuServisi
{
    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    // Seçilen hizmeti o gün verebilen hekimlerin boş saatleri.
    public async Task<List<UygunSaatDto>> UygunSaatleriGetir(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet?.Klinik == null)
            return new List<UygunSaatDto>();

        // Hizmeti veren hekimler sorgusu veritabanında kurulur (LINQ to Entities).
        var hekimler = await _db.Hekimler
            .Include(h => h.Musaitlikler)
            .Where(h => h.Hizmetler.Any(x => x.Id == hizmetId))
            .OrderBy(h => h.AdSoyad)
            .ToListAsync();

        var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSon = gunBas.AddDays(1);
        var dolu = await _db.Randevular
            .Where(r => r.Baslangic >= gunBas && r.Baslangic < gunSon && r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => new { r.HekimId, r.HayvanId, r.Baslangic, r.SureDakika })
            .ToListAsync();

        var sonuc = new List<UygunSaatDto>();
        var gun = (int)tarih.DayOfWeek;
        var simdi = DateTime.Now;

        foreach (var hekim in hekimler)
        {
            var musait = hekim.Musaitlikler.FirstOrDefault(m => m.HaftaninGunu == gun);
            if (musait == null)
                continue;

            // Klinik saati ile hekim saatinin kesişimi dışına randevu yazılmaz.
            var bas = musait.Baslangic > hizmet.Klinik.Acilis ? musait.Baslangic : hizmet.Klinik.Acilis;
            var bit = musait.Bitis < hizmet.Klinik.Kapanis ? musait.Bitis : hizmet.Klinik.Kapanis;
            if (bas.AddMinutes(hizmet.SureDakika) > bit)
                continue;

            for (var saat = bas; saat.AddMinutes(hizmet.SureDakika) <= bit; saat = saat.AddMinutes(30))
            {
                var randevuBas = tarih.ToDateTime(saat);
                if (randevuBas <= simdi)
                    continue;

                var randevuBit = randevuBas.AddMinutes(hizmet.SureDakika);
                var cakisma = dolu.Any(r =>
                    r.HekimId == hekim.Id &&
                    r.Baslangic < randevuBit &&
                    r.Baslangic.AddMinutes(r.SureDakika) > randevuBas);
                if (cakisma)
                    continue;

                sonuc.Add(new UygunSaatDto
                {
                    HekimId = hekim.Id,
                    HekimAdi = hekim.AdSoyad,
                    Uzmanlik = hekim.Uzmanlik,
                    Baslangic = randevuBas,
                    Saat = $"{saat:HH:mm} – {saat.AddMinutes(hizmet.SureDakika):HH:mm}"
                });
            }
        }

        return sonuc;
    }

    // Yeni randevu. Çakışırsa nedenini Mesaj alanında döndürür, kayıt açmaz.
    public async Task<IslemSonucu> Olustur(string sahipId, bool yonetici, int hayvanId, int hizmetId, int hekimId, DateTime baslangic)
    {
        var hayvan = await _db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null)
            return IslemSonucu.Hata("Hayvan bulunamadı.");
        if (!yonetici && hayvan.SahipId != sahipId)
            return IslemSonucu.Hata("Bu hayvan size ait değil.");

        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet?.Klinik == null)
            return IslemSonucu.Hata("Hizmet bulunamadı.");

        var hekim = await _db.Hekimler
            .Include(h => h.Hizmetler)
            .Include(h => h.Musaitlikler)
            .FirstOrDefaultAsync(h => h.Id == hekimId);
        if (hekim == null)
            return IslemSonucu.Hata("Hekim bulunamadı.");
        if (hekim.Hizmetler.All(h => h.Id != hizmetId))
            return IslemSonucu.Hata($"{hekim.AdSoyad} bu hizmeti vermiyor.");

        var neden = await NedenUygunDegil(hizmet, hekim, hayvanId, baslangic);
        if (neden != null)
            return IslemSonucu.Hata(neden);

        var randevu = new Randevu
        {
            HayvanId = hayvanId,
            HizmetId = hizmetId,
            HekimId = hekimId,
            Baslangic = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        return IslemSonucu.Tamam(
            $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH:mm} randevusu bekliyor durumunda oluşturuldu.",
            randevu.Id);
    }

    // Üyenin kendi hayvanı. Yönetici bütün kayıtlarda arar.
    // Karşılaştırma bellekte: SQLite Türkçe büyük/küçük harfi doğru bilmez.
    public async Task<List<EvcilHayvan>> HayvanAdlaBul(string sahipId, bool yonetici, string hayvanAdi)
    {
        var ad = hayvanAdi.Trim();
        var sorgu = _db.Hayvanlar.Include(h => h.Asilar).AsQueryable();
        if (!yonetici)
            sorgu = sorgu.Where(h => h.SahipId == sahipId);

        var liste = await sorgu.ToListAsync();
        return liste
            .Where(h => string.Equals(h.Ad, ad, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    public async Task<List<AsiDto>> AsiListesi(int hayvanId)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sinir = bugun.AddDays(30);

        return await _db.AsiKayitlari
            .Where(a => a.HayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Yaklasiyor = a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= sinir
            })
            .ToListAsync();
    }

    // Reddedilenler ciroya girmez. Gruplama LINQ ile veritabanında yapılır.
    public async Task<List<HizmetRaporDto>> HizmetRaporu()
    {
        return await (
            from r in _db.Randevular
            join h in _db.Hizmetler on r.HizmetId equals h.Id
            where r.Durum != RandevuDurumu.Reddedildi
            group r by new { h.Id, h.Ad } into g
            orderby g.Sum(x => x.Ucret) descending
            select new HizmetRaporDto
            {
                HizmetId = g.Key.Id,
                HizmetAdi = g.Key.Ad,
                RandevuSayisi = g.Count(),
                Ciro = g.Sum(x => x.Ucret)
            }).ToListAsync();
    }

    // Uygun değilse Türkçe gerekçe, uygunsa null.
    private async Task<string?> NedenUygunDegil(Hizmet hizmet, Hekim hekim, int hayvanId, DateTime baslangic)
    {
        if (baslangic <= DateTime.Now)
            return "Geçmiş bir saate randevu alınamaz.";

        var gun = (int)baslangic.DayOfWeek;
        var saat = TimeOnly.FromDateTime(baslangic);
        var bitisSaat = saat.AddMinutes(hizmet.SureDakika);
        var musait = hekim.Musaitlikler.FirstOrDefault(m => m.HaftaninGunu == gun);
        if (musait == null)
            return $"{hekim.AdSoyad} {GunAdlari.Yaz(gun)} günü çalışmıyor.";
        if (saat < musait.Baslangic || bitisSaat > musait.Bitis)
            return "Seçilen saat hekimin müsaitlik aralığının dışında. Hizmet süresi de bu aralığa sığmalıdır.";
        if (saat < hizmet.Klinik!.Acilis || bitisSaat > hizmet.Klinik.Kapanis)
            return "Seçilen saat kliniğin çalışma saatinin dışında.";

        var randevuBit = baslangic.AddMinutes(hizmet.SureDakika);
        var ayniGunBas = baslangic.Date;
        var ayniGunSon = ayniGunBas.AddDays(1);
        var dolular = await _db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Baslangic >= ayniGunBas && r.Baslangic < ayniGunSon)
            .Where(r => r.HekimId == hekim.Id || r.HayvanId == hayvanId)
            .ToListAsync();

        var hekimCakismasi = dolular.FirstOrDefault(r =>
            r.HekimId == hekim.Id &&
            r.Baslangic < randevuBit &&
            r.Baslangic.AddMinutes(r.SureDakika) > baslangic);
        if (hekimCakismasi != null)
        {
            var doluBit = hekimCakismasi.Baslangic.AddMinutes(hekimCakismasi.SureDakika);
            return $"Bu saat dolu. {hekim.AdSoyad} {hekimCakismasi.Baslangic:HH:mm}-{doluBit:HH:mm} arasında başka bir randevuda (hizmet süresi çakışmaya dahil).";
        }

        var hayvanCakismasi = dolular.FirstOrDefault(r =>
            r.HayvanId == hayvanId &&
            r.Baslangic < randevuBit &&
            r.Baslangic.AddMinutes(r.SureDakika) > baslangic);
        if (hayvanCakismasi != null)
            return "Bu hayvanın aynı saatte başka bir randevusu var.";

        return null;
    }
}

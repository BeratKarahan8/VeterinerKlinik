# Pati Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası:** b241210103
- **Ad soyadı:** Berat Karahan
- **Ders grubu:** 1B
- **GitHub:** https://github.com/BeratKarahan8/VeterinerKlinik

ASP.NET Core MVC (.NET 10) ile yazılmış veteriner kliniği uygulaması. Klinik, hizmet, hekim, evcil hayvan, aşı ve randevu buradan yönetilir. Randevu **Bekliyor** durumunda açılır; ilgili hekim onaylar, reddeder veya muayene notu girer.

Sayfa, REST API ve MCP aynı `RandevuServisi` sınıfını kullanır. Formlar ViewModel ile gelir, doğrulama hem tarayıcıda hem sunucuda çalışır. Yetki Identity rolleriyledir: Admin her kaydı görür, veteriner yalnız kendi randevusunu yönetir, üye yalnız kendi hayvanını görür. Başkasının id'si 404 döner.

## Çalıştırma

```bash
dotnet run
```

Adres: http://localhost:5102

| Rol | E-posta | Parola |
|---|---|---|
| Admin | b241210103@sakarya.edu.tr | sau |
| Veteriner | busra.karakas@pati.local | Hekim123 |
| Veteriner | berat.karahan@pati.local | Hekim123 |
| Üye | baran.mizan@pati.local | Uye12345 |

İlk açılışta örnek veri yazılır: klinik, iki hekim, Pamuk adlı kedi, bir aşı ve bir bekleyen randevu.

## Veritabanı

SQLite (`veteriner.db`, depoya konmaz). Şema Code First migration ile kurulur. Randevu, hizmetin o andaki süre ve ücretini saklar. Reddedilmemiş randevular süreleri kadar çakışma hesabına girer.

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : sahip
    Kullanici ||--o| Hekim : hesap
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Hekim : calistirir
    Hekim }o--o{ Hizmet : verebilir
    Hekim ||--o{ Musaitlik : saat
    EvcilHayvan ||--o{ AsiKaydi : asi
    EvcilHayvan ||--o{ Randevu : randevu
    Hizmet ||--o{ Randevu : hizmet
    Hekim ||--o{ Randevu : hekim
```

## Ekran görüntüleri

Sunumdan önce buraya eklenecek: ana sayfa, randevu saat listesi, hekim paneli, rapor JSON'u ve MCP Inspector çağrısı.

## REST API

Giriş zorunlu. Çerez veya `Authorization: Bearer <anahtar>` kabul edilir. Giriş yoksa 401, yetki yoksa 403. Cevap DTO'dur, entity değildir.

| Metot | Adres | Kod |
|---|---|---|
| GET | `/api/hekimler` | 200 |
| GET | `/api/uygun-saatler?hizmetId=1&tarih=2026-12-04` | 200, bozuk istek 400, hizmet yoksa 404 |
| GET | `/api/hayvanlar/{id}/asilar` | 200, yoksa veya başkasına aitse 404 |
| POST | `/api/hayvanlar/{id}/asilar` | 201 |
| GET | `/api/rapor/hizmetler` | 200, admin değilse 403 |

Örnek istek ve cevap:

```http
GET /api/hayvanlar/1/asilar
```

```json
[
  {
    "id": 1,
    "asiAdi": "Karma aşı",
    "yapildigiTarih": "2026-06-03",
    "sonrakiDozTarihi": "2026-12-15",
    "yaklasiyor": true
  }
]
```

Rapor, reddedilenler hariç hizmete göre adet ve ciroyu LINQ `group by` ile hesaplar.

## MCP

Adres: `http://localhost:5102/mcp`  
Başlık: `Authorization: Bearer ...` (anahtar Profil sayfasında, depoya yazılmaz).

| Araç | Ne yapar |
|---|---|
| `uygun_saatler(hizmetId, tarih)` | O gün boş hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Yalnızca giriş yapan kullanıcının hayvanının aşılarını döner |
| `randevu_olustur(...)` | Bekliyor durumunda randevu açar; çakışırsa nedenini yazar |

Çakışma örneği: Pamuk, hizmet 1, hekim 1, `2026-12-04T10:00` → "Bu saat dolu. Büşra Karakaş 10:00-10:30 arasında başka bir randevuda."

Inspector: `npx @modelcontextprotocol/inspector` — transport Streamable HTTP, URL yukarıdaki adres, header'a Bearer anahtarı.

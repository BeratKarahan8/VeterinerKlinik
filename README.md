# Pati Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası:** b241210103
- **Ad soyadı:** Berat Karahan
- **Ders grubu:** 1B
- **GitHub:** https://github.com/BeratKarahan8/VeterinerKlinik

## Proje

ASP.NET Core MVC (.NET 10) ile yazılmış bir veteriner kliniği uygulamasıdır.
Klinik, hizmet, hekim, evcil hayvan, aşı kaydı ve randevu buradan yönetilir.
Randevu önce **Bekliyor** durumunda oluşur; ilgili hekim onaylar, reddeder veya muayene notu girer.
Aynı iş kuralları üç yerden çağrılır: MVC sayfaları, REST API ve MCP araçları. Hepsi `RandevuServisi` sınıfını kullanır.

Ders notlarındaki kalıplar kullanıldı: layout, View Component, form + ViewModel (entity doğrudan post edilmez), Tag Helper, istemci ve sunucu doğrulaması, EF Core Code First, migration, LINQ, Identity ve rol.

## Çalıştırma

```bash
dotnet run
```

Tarayıcı: http://localhost:5102

İlk açılışta migration uygulanır ve örnek veri yazılır (klinik, iki hekim, Pamuk adlı kedi, bir aşı, bir tamamlanmış ve bir bekleyen randevu).

| Rol | E-posta | Parola |
|---|---|---|
| Admin | b241210103@sakarya.edu.tr | sau |
| Veteriner | elif.yilmaz@pati.local | Hekim123 |
| Veteriner | mehmet.kaya@pati.local | Hekim123 |
| Üye | ayse.demir@pati.local | Uye12345 |

## Roller

- **Admin:** klinik, hizmet, hekim, rapor ve bütün kayıtlar.
- **Veteriner:** yalnızca kendi randevusunu onaylar, reddeder, muayene notu girer. Başka hekimin randevusunu adres çubuğundan açamaz.
- **Üye:** hayvan ekler, aşı girer, randevu alır. Başka üyenin hayvan veya randevu id'si 404 döner.

## Veritabanı

SQLite dosyası `veteriner.db` (depoya konmaz). Şema Code First migration ile kurulur.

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

- Bir hekim birden fazla hizmet verebilir; bir hizmeti birden fazla hekim verebilir.
- Randevu, hizmetin o andaki süre ve ücretini kendi üstünde saklar.
- Reddedilmemiş randevular, süreleri kadar çakışma hesabına girer.
- Müsaitlik, haftanın günü + saat aralığıdır ve klinik saatiyle kesiştirilir.

## Ekranlar

Sunumdan önce bu bölüme kendi ekran görüntülerinizi ekleyin (aşağıdaki sayfalar yeterli):

1. Ana sayfa — hizmet kartları ve ücret (`<ucret>` Tag Helper, örn. 1.200,00 ₺)
2. Üye girişi sonrası yaklaşan aşı uyarısı (View Component)
3. Randevu alma — jQuery'nin `/api/uygun-saatler` ile doldurduğu saat listesi (dolu saat listede yoktur)
4. Hekim paneli — Onayla / Reddet / Not gir
5. Yönetim — kullanıcılar
6. Rapor sayfasındaki ham JSON

MCP Inspector ekran görüntüsü de bu dosyaya konmalıdır (aşağıdaki adımlar).

## REST API

Kimlik doğrulama zorunludur. Tarayıcı çerezi veya `Authorization: Bearer <mcp-anahtarı>` kabul edilir.
Giriş yoksa **401**, yetki yoksa **403** (login sayfasına yönlendirmez). Cevaplar entity değil DTO'dur.

| Metot | Adres | Kod |
|---|---|---|
| GET | `/api/hekimler` | 200 |
| GET | `/api/uygun-saatler?hizmetId=1&tarih=2026-12-04` | 200, parametre bozuksa 400, hizmet yoksa 404 |
| GET | `/api/hayvanlar/{id}/asilar` | 200, hayvan yok veya size ait değilse 404 |
| POST | `/api/hayvanlar/{id}/asilar` | 201 |
| GET | `/api/rapor/hizmetler` | 200, admin değilse 403 |

Örnek istek:

```http
GET /api/hayvanlar/1/asilar
```

Örnek cevap (200):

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

Rapor, reddedilenler hariç hizmete göre randevu sayısı ve ciroyu LINQ `group by` ile hesaplar. Temiz kurulumda (örnek veriyle ilk açılış) cevap:

```json
[
  { "hizmetId": 1, "hizmetAdi": "Muayene", "randevuSayisi": 2, "ciro": 1000.0 }
]
```

Hatalı istek (400):

```json
{ "mesaj": "hizmetId ve tarih (yyyy-MM-dd) zorunludur." }
```

Aşı ekleme (201):

```http
POST /api/hayvanlar/1/asilar
Content-Type: application/json

{ "asiAdi": "Kuduz", "yapildigiTarih": "2026-01-10", "sonrakiDozTarihi": "2027-01-10" }
```

## MCP

Uç: `http://localhost:5102/mcp`  
Yetkilendirme: profil sayfasındaki anahtar.

```http
Authorization: Bearer BURAYA-PROFILDEKI-ANAHTAR
```

Anahtar veritabanında üretilir, kaynak koduna ve GitHub'a yazılmaz. Admin, Yönetim sayfasında bütün anahtarları görür.

Üç araç vardır. Biri veri yazar.

| Araç | Ne yapar |
|---|---|
| `uygun_saatler(hizmetId, tarih)` | O gün boş hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Yalnızca giriş yapan kullanıcının hayvanının aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, hekimId, tarihSaat)` | Bekliyor durumunda randevu açar; çakışırsa nedenini yazar, kayıt açmaz |

Çakışma örneği: `randevu_olustur` Pamuk, hizmet 1, hekim 1, `2026-12-04T10:00`  
Cevap: "Bu saat dolu. Elif Yılmaz 10:00-10:30 arasında başka bir randevuda (hizmet süresi çakışmaya dahil)."

### MCP Inspector

```bash
npx @modelcontextprotocol/inspector
```

- Transport: Streamable HTTP
- URL: `http://localhost:5102/mcp`
- Header: `Authorization` = `Bearer ...` (Profil sayfasındaki anahtar)
- Üye anahtarıyla `asi_takvimi` → hayvanAdi: `Pamuk`
- Aynı anahtarla `randevu_olustur` çakışan bir saatte denenirse gerekçe metni gelir

Bu çağrıların ekran görüntüsünü README'ye ekleyin.

## Doğrulama

- Veri açıklamaları (`[Required]`, `[Range]`, `[EmailAddress]`, `[Compare]`) hem sunucuda hem jQuery Validate ile tarayıcıda çalışır.
- `BuyukHarfleBaslar` kendi attribute'ümüzdür; `data-val-buyukharf` ile istemciye de yazılır.
- Ücret alanında Türkçe biçim geçerlidir: `120,50`.
- Formlar anti-forgery token taşır. Kayıtta rol alanı yoktur; her yeni üye sunucuda `Uye` yapılır.

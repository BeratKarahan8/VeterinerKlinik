namespace VeterinerKlinik.Models;

// Klinikte çalışan veteriner. Giriş hesabıyla KullaniciId üzerinden bağlıdır.
public class Hekim
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // AspNetUsers tablosundaki satırın Id'si. Hekim panele bu hesapla girer.
    public string KullaniciId { get; set; } = "";
    public Kullanici? Kullanici { get; set; }

    public string AdSoyad { get; set; } = "";
    public string Uzmanlik { get; set; } = "";

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Musaitlik> Musaitlikler { get; set; } = new();
}

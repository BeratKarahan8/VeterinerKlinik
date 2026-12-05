namespace VeterinerKlinik.Models;

// Yapılmış bir aşı ve varsa bir sonraki dozun tarihi.
public class AsiKaydi
{
    public int Id { get; set; }
    public int HayvanId { get; set; }
    public EvcilHayvan? Hayvan { get; set; }

    public string AsiAdi { get; set; } = "";
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}

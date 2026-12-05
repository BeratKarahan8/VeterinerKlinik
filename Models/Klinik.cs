namespace VeterinerKlinik.Models;

// Kliniğin kendisi: adresi ve o gün hangi saatler arasında açık olduğu.
public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Telefon { get; set; } = "";

    // TimeOnly sadece saat tutar, gün tutmaz (09:00 gibi).
    public TimeOnly Acilis { get; set; }
    public TimeOnly Kapanis { get; set; }

    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Hekim> Hekimler { get; set; } = new();
}

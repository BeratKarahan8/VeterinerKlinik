namespace VeterinerKlinik.Models;

// Kliniğin sattığı iş: muayene, aşı, tıraş... Süresi çakışma hesabına girer.
public class Hizmet
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    // Bu hizmeti verebilen hekimler (çoktan çoğa).
    public List<Hekim> Hekimler { get; set; } = new();
}

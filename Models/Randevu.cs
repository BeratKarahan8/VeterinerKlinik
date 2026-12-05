namespace VeterinerKlinik.Models;

// Alınmış bir randevu. Süre ve ücret, hizmet sonradan değişse de o günkü haliyle saklanır.
public class Randevu
{
    public int Id { get; set; }

    public int HayvanId { get; set; }
    public EvcilHayvan? Hayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int HekimId { get; set; }
    public Hekim? Hekim { get; set; }

    public DateTime Baslangic { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    public string? MuayeneNotu { get; set; }
    public string? RedNedeni { get; set; }
}

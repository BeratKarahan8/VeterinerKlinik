namespace VeterinerKlinik.Models;

// Bir üyeye ait evcil hayvan. SahipId, başkasının kaydını id ile açmayı engellemek için kullanılır.
public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = "";
    public Kullanici? Sahip { get; set; }

    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }

    // wwwroot altındaki göreli yol, örneğin /fotograflar/abc.jpg. Boş olabilir.
    public string? FotografYolu { get; set; }

    public List<AsiKaydi> Asilar { get; set; } = new();
}

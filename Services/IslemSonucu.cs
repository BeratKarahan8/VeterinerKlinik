namespace VeterinerKlinik.Services;

// Servis katmanı "oldu / olmadı" cevabını bu sınıfla döndürür.
// MVC, API ve MCP aynı mesajı kullanır; kural üç yerde ayrı yazılmaz.
public class IslemSonucu
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = "";
    public int? OlusanId { get; set; }

    public static IslemSonucu Tamam(string mesaj, int? id = null) =>
        new() { Basarili = true, Mesaj = mesaj, OlusanId = id };

    public static IslemSonucu Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}

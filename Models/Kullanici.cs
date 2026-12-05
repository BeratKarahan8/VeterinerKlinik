using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

// Sisteme giriş yapan herkes (admin, veteriner, hayvan sahibi) bu sınıftan oluşur.
// IdentityUser'dan türediği için e-posta, parola özeti gibi alanlar zaten içinde var,
// biz sadece ekstra olarak ad soyad tutuyoruz.
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    // MCP istemcisi bu anahtarı "Authorization: Bearer ..." diye gönderir.
    // Anahtar veritabanında durur, kaynak koduna yazılmaz.
    public string? McpAnahtari { get; set; }
}

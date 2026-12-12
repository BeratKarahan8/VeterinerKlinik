using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Guvenlik;

// MCP ve API, tarayıcı çerezi yerine "Authorization: Bearer <anahtar>" gönderebilir.
// Anahtar, kullanıcının kendi profilinde görünen McpAnahtari alanıdır.
public class McpAnahtarHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UserManager<Kullanici> _kullanicilar;

    public McpAnahtarHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> secenekler,
        ILoggerFactory loglayici,
        UrlEncoder kodlayici,
        UserManager<Kullanici> kullanicilar)
        : base(secenekler, loglayici, kodlayici)
    {
        _kullanicilar = kullanicilar;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (anahtar.Length == 0)
            return AuthenticateResult.Fail("Anahtar boş.");

        var kullanici = await _kullanicilar.Users.FirstOrDefaultAsync(k => k.McpAnahtari == anahtar);
        if (kullanici == null)
            return AuthenticateResult.Fail("MCP anahtarı geçersiz.");

        // Çerezle girişteki rollerin aynısı bu istek için de geçerli olsun.
        var roller = await _kullanicilar.GetRolesAsync(kullanici);
        var iddialar = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? ""),
            new(ClaimTypes.Email, kullanici.Email ?? "")
        };
        iddialar.AddRange(roller.Select(r => new Claim(ClaimTypes.Role, r)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(iddialar, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}

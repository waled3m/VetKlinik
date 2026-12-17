using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP ucu (/mcp) için kimlik doğrulama yöntemi (authentication scheme).
// İstekteki "Authorization: Bearer vk_..." başlığından anahtarı okur, anahtarın sahibini bulur ve
// isteği o kullanıcı adına çalıştırır. Web sitesindeki çerezli girişten bağımsızdır; sadece /mcp'de kullanılır
// (Program.cs: "McpKullanicisi" politikası).
public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtari";
    public const string PolitikaAdi = "McpKullanicisi";

    private readonly IMcpAnahtarServisi _anahtarServisi;
    private readonly IUserClaimsPrincipalFactory<Kullanici> _kimlikFabrikasi;

    public McpAnahtarDogrulayici(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpAnahtarServisi anahtarServisi,
        IUserClaimsPrincipalFactory<Kullanici> kimlikFabrikasi)
        : base(options, logger, encoder)
    {
        _anahtarServisi = anahtarServisi;
        _kimlikFabrikasi = kimlikFabrikasi;
    }

    // Her istekte çalışır: "Bu isteği gönderen kim?"
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            // Anahtar gönderilmemiş: kimlik yok. Politika bu durumda 401 döndürür.
            return AuthenticateResult.NoResult();
        }

        var anahtar = baslik["Bearer ".Length..].Trim();
        var kullanici = await _anahtarServisi.AnahtarSahibiniBulAsync(anahtar);
        if (kullanici is null)
        {
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");
        }

        // Web girişindekiyle aynı kimlik bilgileri (kullanıcı Id'si, e-posta, roller) oluşturulur.
        // Böylece [Authorize(Roles = ...)] ve UserManager.GetUserId(...) burada da aynı şekilde çalışır.
        var kimlik = await _kimlikFabrikasi.CreateAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, SemaAdi));
    }

    // Kimlik yoksa veya anahtar geçersizse: 401 ve ne yapılması gerektiğini anlatan kısa bir mesaj.
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        Response.ContentType = "text/plain; charset=utf-8";
        await Response.WriteAsync(
            "MCP anahtarı eksik veya geçersiz. Anahtarınızı VetKlinik sitesindeki \"Yapay Zekâ (MCP)\" sayfasından alıp " +
            "\"Authorization: Bearer <anahtar>\" başlığıyla gönderin.");
    }
}

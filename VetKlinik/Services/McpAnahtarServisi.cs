using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Anahtarın KENDİSİ hiçbir yerde saklanmaz; veritabanında sadece SHA-256 özeti (hash) tutulur.
// Veritabanı ele geçse bile özetten anahtar geri elde edilemez (şifrelerin saklanması gibi).
//
// Özet, Identity'nin hazır "AspNetUserTokens" tablosunda tutulur. Bu tablo kullanıcıya ait token'ları
// saklamak için vardır (sütunlar: UserId, LoginProvider, Name, Value). Bu yüzden yeni tablo/migration gerekmez.
public class McpAnahtarServisi : IMcpAnahtarServisi
{
    // AspNetUserTokens kayıtlarının LoginProvider ve Name değerleri.
    private const string Saglayici = "VetKlinikMcp";
    private const string OzetAdi = "AnahtarOzeti";
    private const string TarihAdi = "OlusturmaTarihi";

    private readonly AppDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public McpAnahtarServisi(AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<string> YeniAnahtarOlusturAsync(Kullanici kullanici)
    {
        // 32 bayt (256 bit) kriptografik rastgele sayı: tahmin edilemez. Base64Url: adreste/başlıkta sorun çıkarmayan harfler.
        // "vk_" öneki, anahtarın VetKlinik'e ait olduğunu belli eder.
        var anahtar = "vk_" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

        // Aynı LoginProvider + Name ile yeniden yazmak eski kaydın üzerine yazar: eski anahtar geçersiz olur.
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(kullanici, Saglayici, OzetAdi, Ozet(anahtar));
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi,
            DateTime.Now.ToString("O", CultureInfo.InvariantCulture));

        return anahtar;
    }

    public async Task<DateTime?> AnahtarTarihiAsync(Kullanici kullanici)
    {
        var tarih = await _kullaniciYoneticisi.GetAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi);
        return tarih is null ? null : DateTime.Parse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }

    public async Task AnahtariSilAsync(Kullanici kullanici)
    {
        await _kullaniciYoneticisi.RemoveAuthenticationTokenAsync(kullanici, Saglayici, OzetAdi);
        await _kullaniciYoneticisi.RemoveAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi);
    }

    public async Task<Kullanici?> AnahtarSahibiniBulAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            return null;
        }

        // Gelen anahtarın özeti alınır ve tabloda aranır; eşleşen kaydın UserId'si anahtarın sahibidir.
        var ozet = Ozet(anahtar);
        var kullaniciId = await _db.UserTokens
            .Where(t => t.LoginProvider == Saglayici && t.Name == OzetAdi && t.Value == ozet)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();

        return kullaniciId is null ? null : await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
    }

    // SHA-256 özeti, 64 karakterlik onaltılık (hex) metin olarak.
    // Şifrelerde yavaş özet (PBKDF2) kullanılır, çünkü insanların şifreleri tahmin edilebilir. Bu anahtar ise
    // 256 bit rastgele olduğundan tahmin edilemez; hızlı SHA-256 yeterlidir ve özetle tabloda arama yapılabilir.
    private static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}

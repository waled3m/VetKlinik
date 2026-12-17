using VetKlinik.Models;

namespace VetKlinik.Services;

// MCP erişim anahtarı: hayvan sahibinin yapay zekâ asistanını (MCP istemcisi) kendi hesabına bağladığı kişisel anahtar.
// Web sitesi giriş için çerez (cookie) kullanır; MCP istemcisi (Claude Desktop, VS Code, MCP Inspector) çerez
// kullanamaz, her isteğe "Authorization: Bearer <anahtar>" başlığını ekler.
public interface IMcpAnahtarServisi
{
    // Yeni anahtar üretir ve anahtarın kendisini döner (kullanıcıya sadece bir kez gösterilir).
    // Kullanıcının eski anahtarı varsa geçersiz olur (her kullanıcının tek anahtarı vardır).
    Task<string> YeniAnahtarOlusturAsync(Kullanici kullanici);

    // Aktif anahtarın oluşturulma zamanı; anahtar yoksa null.
    Task<DateTime?> AnahtarTarihiAsync(Kullanici kullanici);

    // Anahtarı iptal eder: o anahtarı kullanan asistan artık hesaba erişemez.
    Task AnahtariSilAsync(Kullanici kullanici);

    // İstekle gelen anahtarın sahibi olan kullanıcı; anahtar geçersizse null.
    Task<Kullanici?> AnahtarSahibiniBulAsync(string anahtar);
}

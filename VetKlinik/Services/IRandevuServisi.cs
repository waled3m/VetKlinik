using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu almak için gereken bilgiler (kim aldığı ayrıca sahipId olarak verilir).
public record RandevuTalebi(int EvcilHayvanId, int VeterinerId, int HizmetId, DateTime BaslangicZamani);

// Randevu iş kuralları tek bir yerde: bu servis.
// Controller sadece formu alır ve servisi çağırır. İleride REST API ve MCP sunucusu da
// AYNI servisi kullanacak; böylece kurallar (çakışma, çalışma saati ...) üç kere yazılmaz.
public interface IRandevuServisi
{
    // Kuralları kontrol eder, uygunsa "Bekliyor" durumunda yeni randevu oluşturur.
    Task<IslemSonucu<Randevu>> OlusturAsync(string sahipId, RandevuTalebi talep);

    // Hayvan sahibinin bütün randevuları (yeniden eskiye).
    Task<List<Randevu>> SahibinRandevulariAsync(string sahipId);

    // Hayvan sahibi kendi randevusunu iptal eder.
    Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId);
}

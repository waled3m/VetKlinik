using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

// Evcil hayvanla ilgili, birden fazla yerin (REST API, MCP) kullandığı işlemler.
// IRandevuServisi gibi: kural tek yerde yazılır, herkes bu servisi çağırır.
public interface IHayvanServisi
{
    // Hayvanın aşı geçmişi ve yaklaşan aşıları.
    // Hayvan yoksa VEYA bu sahibe ait değilse null döner: başkasının hayvanı "yok" sayılır.
    Task<AsiTakvimiDto?> AsiTakvimiAsync(int hayvanId, string sahipId);

    // Sahibin hayvanını ADIYLA bulur ve Id'sini döner. MCP araçları kullanır: kullanıcı yapay zekâya
    // "Pamuk'un aşısı ne zaman?" der, Id söylemez. Sadece bu sahibin hayvanlarına bakılır.
    // Bulunamazsa hata mesajında sahibin kendi hayvanlarının adları yazar (asistan doğru adı seçebilsin).
    Task<IslemSonucu<int>> AdlaHayvanBulAsync(string sahipId, string hayvanAdi);
}

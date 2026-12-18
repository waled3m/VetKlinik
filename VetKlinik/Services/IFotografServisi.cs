namespace VetKlinik.Services;

// Evcil hayvan fotoğraflarını kontrol eden, diske kaydeden ve silen servis.
// (Ödev: "İsteğe bağlı olarak fotoğraf yüklenebilir.")
public interface IFotografServisi
{
    // Dosya fotoğraf olarak kabul edilebilir mi (uzantı ve boyut)? Uygunsa null, değilse hata mesajı döner.
    string? KontrolEt(IFormFile dosya);

    // Fotoğrafı kaydeder ve sayfalarda kullanılacak adresini döner (ör. "/uploads/hayvanlar/3f2a9c....jpg").
    Task<string> KaydetAsync(IFormFile dosya);

    // Daha önce kaydedilmiş fotoğrafı diskten siler (adres boşsa hiçbir şey yapmaz).
    void Sil(string? fotografYolu);
}

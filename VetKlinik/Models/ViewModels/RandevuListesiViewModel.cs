using VetKlinik.Models.Enums;

namespace VetKlinik.Models.ViewModels;

// Admin ve veterinerin randevu listesi sayfasının modeli (RandevularController.Index).
public class RandevuListesiViewModel
{
    public List<Randevu> Randevular { get; set; } = new();

    // Hangi durum sekmesi seçili? null = "Tümü".
    public RandevuDurumu? SeciliDurum { get; set; }

    // Her sekmenin yanında yazan sayı (ör. "Bekliyor (3)").
    public Dictionary<RandevuDurumu, int> DurumSayilari { get; set; } = new();
}

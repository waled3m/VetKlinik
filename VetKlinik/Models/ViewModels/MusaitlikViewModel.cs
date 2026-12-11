using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

// Bir veterinerin çalışma saatleri sayfası: üstte mevcut aralıkların listesi, altta yeni aralık formu.
public class MusaitlikViewModel
{
    // ---------- Sayfada gösterilen bilgiler (formdan okunmaz) ----------
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;

    // Yeni aralık klinik çalışma saatlerinin dışına taşamaz.
    public TimeOnly KlinikAcilis { get; set; }
    public TimeOnly KlinikKapanis { get; set; }

    public List<MusaitlikSaati> Saatler { get; set; } = new();

    // ---------- Yeni çalışma aralığı formu ----------
    // Aynı saatleri birkaç güne birden eklemek için gün seçimi çoklu (ör. Pazartesi - Cuma, 09:00 - 17:00).
    [Display(Name = "Günler")]
    public List<DayOfWeek> SeciliGunler { get; set; } = new();

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Enums;

// Randevunun yaşam döngüsü:
// Bekliyor -> (Admin/Veteriner) Onaylandi veya Reddedildi -> Onaylandi ise muayene sonrası Tamamlandi.
public enum RandevuDurumu
{
    Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}

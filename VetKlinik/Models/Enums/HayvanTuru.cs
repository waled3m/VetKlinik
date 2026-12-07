using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Enums;

// Evcil hayvanın türü. Veritabanında sayı (int) olarak saklanır.
public enum HayvanTuru
{
    Kedi = 1,
    [Display(Name = "Köpek")] Kopek = 2,
    [Display(Name = "Kuş")] Kus = 3,
    [Display(Name = "Tavşan")] Tavsan = 4,
    Hamster = 5,
    [Display(Name = "Sürüngen")] Surungen = 6,
    [Display(Name = "Diğer")] Diger = 99
}

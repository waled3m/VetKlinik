using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models.ViewModels;

// "Randevu Al" formunun modeli.
// Üstteki 4 alan formdan gelir; alttaki listeler sadece açılır menüleri doldurmak için (formdan gelmez).
public class RandevuAlViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçmelisiniz.")]
    [Display(Name = "Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçmelisiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçmelisiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat seçmelisiniz.")]
    [Display(Name = "Tarih / Saat")]
    public DateTime? BaslangicZamani { get; set; }

    // ---- Açılır menü seçenekleri ----
    // [ValidateNever]: bunlar formdan gelmediği için doğrulamaya katılmasın.
    [ValidateNever]
    public List<EvcilHayvan> Hayvanlar { get; set; } = new();

    // Veterinerler hizmetleri ve çalışma saatleriyle birlikte gelir:
    // sayfadaki küçük JavaScript, seçilen veterinerin hizmetlerini ve saatlerini göstermek için kullanır.
    [ValidateNever]
    public List<Veteriner> Veterinerler { get; set; } = new();

    [ValidateNever]
    public List<Hizmet> Hizmetler { get; set; } = new();
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models.ViewModels;

// Veterinerin muayene sayfası: randevu ve hayvan bilgileri, hayvanın önceki muayeneleri ve aşıları,
// en altta muayene notu formu.
public class MuayeneViewModel
{
    // ---------- Formdan gelen tek alan ----------
    [Required(ErrorMessage = "Muayene notu boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    // ---------- Sadece ekranda gösterilenler ----------
    // [ValidateNever]: bunlar formdan gelmediği için doğrulamaya katılmasın.
    [ValidateNever]
    public Randevu Randevu { get; set; } = new();

    [ValidateNever]
    public List<Randevu> OncekiMuayeneler { get; set; } = new();

    [ValidateNever]
    public List<AsiKaydi> Asilar { get; set; } = new();
}

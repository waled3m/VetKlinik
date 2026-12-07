using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Veteriner uzmanlık alanı: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    // Çoka-çok: bu alanda uzman olan veterinerler.
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}

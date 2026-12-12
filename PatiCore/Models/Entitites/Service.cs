using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatiCore.Models.Entities;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre(Dakika)")]
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Ücret alanı zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Required]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
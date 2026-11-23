using System.ComponentModel.DataAnnotations;

namespace PatiCore.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hekim Adı Soyadı")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    // Bağlı olduğu klinik
    [Required]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    // Sisteme giriş yapabilmesi için Identity kullanıcı hesabı
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // İlişkiler
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
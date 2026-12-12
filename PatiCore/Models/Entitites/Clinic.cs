using System.ComponentModel.DataAnnotations;

namespace PatiCore.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur!")]
    [StringLength(150, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur!")]
    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]

    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur!")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur!")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur!")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; }

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
}
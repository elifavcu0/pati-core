using System.ComponentModel.DataAnnotations;

namespace PatiCore.Models.Entities;

public class Vaccination
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Required]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
}
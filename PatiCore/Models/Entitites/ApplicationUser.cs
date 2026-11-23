using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PatiCore.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>(); // Bir kişinin birden fazla hayvanı olabilir.
    public Veterinarian? VeterinarianProfile { get; set; } // Kullanıcı Veteriner rolündeyse hekim profiliyle eşleşir.

}
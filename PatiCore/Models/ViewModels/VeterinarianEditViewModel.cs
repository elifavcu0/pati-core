using System.ComponentModel.DataAnnotations;

namespace PatiCore.Models.ViewModels;

public class VeterinarianEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Kayıtlı E-posta Adresi")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Özgeçmiş en fazla 500 karakter olabilir.")]
    [Display(Name = "Kısa Özgeçmiş / Not (İsteğe Bağlı)")]
    public string? Bio { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Görev Yapacağı Klinik")]
    public int ClinicId { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();
}
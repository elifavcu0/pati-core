using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatiCore.Models.Entities;

public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")]
    Pending = 0,

    [Display(Name = "Onaylandı")]
    Approved = 1,

    [Display(Name = "Reddedildi")]
    Rejected = 2,

    [Display(Name = "Tamamlandı")]
    Completed = 3,

    [Display(Name = "İptal Edildi")]
    Cancelled = 4
}

public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    [Display(Name = "Randevu Tarihi ve Saati")]
    public DateTime AppointmentDateTime { get; set; }

    // Randevu alındığı andaki hizmet süresi ve ücreti burada saklanır
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(1000)]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // İlişkiler
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}
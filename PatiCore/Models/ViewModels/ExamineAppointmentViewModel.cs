using System.ComponentModel.DataAnnotations;
using PatiCore.Models.Entities;

namespace PatiCore.Models.ViewModels;

public class ExamineAppointmentViewModel
{
    public int AppointmentId { get; set; }
    public DateTime AppointmentDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentStatus Status { get; set; }

    public string PetName { get; set; } = string.Empty;
    public string PetSpeciesBreed { get; set; } = string.Empty;
    public DateOnly PetBirthDate { get; set; }
    public decimal PetWeight { get; set; }
    public string OwnerName { get; set; } = string.Empty;

    public string ServiceName { get; set; } = string.Empty;
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Muayene notu alanı zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hekim Muayene ve Tedavi Notu")]
    public string ExaminationNote { get; set; } = string.Empty;

    public List<Vaccination> PetVaccinations { get; set; } = new();
    public List<Appointment> PastAppointments { get; set; } = new();
}
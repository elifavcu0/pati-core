using System.ComponentModel.DataAnnotations;

namespace PatiCore.Models.DTOs;

public class VeterinarianDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<string> Services { get; set; } = new();
}

public class VaccinationItemDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class PetVaccinationReportDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
    public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
}

public class ServiceRevenueReportDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int ActiveAppointments { get; set; }
    public int CancelledOrRejectedAppointments { get; set; }
    public decimal PotentialRevenue { get; set; }
    public decimal RealizedRevenue { get; set; }
}

public class CreateAppointmentApiRequest
{
    [Required(ErrorMessage = "Evcil hayvan ID zorunludur.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim ID zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet ID zorunludur.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    public DateTime AppointmentDateTime { get; set; }
}

public class AppointmentCreatedDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public int VeterinarianId { get; set; }
    public int ServiceId { get; set; }
    public DateTime AppointmentDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
}
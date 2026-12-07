using PatiCore.Models.Entities;
using PatiCore.Models.DTOs;

namespace PatiCore.Services;

public class AvailableSlotDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateTime StartDateTime { get; set; }
}

public interface IPatiCoreService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? veterinarianId = null);

    Task<(bool Success, string Message, Appointment? Appointment)> CreateAppointmentAsync(
        string ownerUserId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime);

    Task<(bool Success, string Message)> UpdatePendingAppointmentAsync(
        int appointmentId,
        string ownerUserId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime);
    Task<(bool Success, string Message)> CancelAppointmentAsync(
            int appointmentId,
            string ownerUserId);
    Task<(bool Success, string Message)> ChangeAppointmentStatusAsync(
    int appointmentId,
    string actorUserId,
    bool isAdmin,
    AppointmentStatus newStatus);

    Task<(bool Success, string Message)> CompleteAppointmentAsync(
        int appointmentId,
        string actorUserId,
        bool isAdmin,
        string examinationNote);

    Task<List<VeterinarianDto>> GetVeterinariansAsync(int? clinicId = null, string? specialization = null);

    Task<PetVaccinationReportDto?> GetPetVaccinationReportAsync(int petId, string? ownerUserId = null);

    Task<PetVaccinationReportDto?> GetPetVaccinationReportByNameAsync(string petName, string ownerUserId);

    Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(int? clinicId = null);

    Task<List<object>> GetServicesCatalogAsync(int? clinicId = null);

    Task<(bool Success, string Message, Appointment? Appointment)> CreateAppointmentByPetNameAsync(
        string ownerUserId,
        string petName,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime);
}
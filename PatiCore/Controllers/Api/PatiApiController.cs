using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.DTOs;
using PatiCore.Models.Entities;
using PatiCore.Services;

namespace PatiCore.Controllers.Api;

[ApiController]
[Route("api")]
public class PatiApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPatiCoreService _patiCoreService;

    public PatiApiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IPatiCoreService patiCoreService)
    {
        _context = context;
        _userManager = userManager;
        _patiCoreService = patiCoreService;
    }

    // örnek: /api/veterinarians?clinicId=1&specialization=Cerrahi
    [HttpGet("veterinarians")]
    [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVeterinarians([FromQuery] int? clinicId, [FromQuery] string? specialization)
    {
        var vets = await _patiCoreService.GetVeterinariansAsync(clinicId, specialization);
        return Ok(vets);
    }

    // örnek: /api/appointments/available?serviceId=1&date=2026-12-15
    [HttpGet("appointments/available")]
    [ProducesResponseType(typeof(List<AvailableSlotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableAppointments(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date,
        [FromQuery] int? veterinarianId)
    {
        if (serviceId <= 0)
            return BadRequest(new { message = "Geçerli bir 'serviceId' parametresi gönderilmelidir." });

        // 9999-12-31 gibi tarihlerde hata veriyordu
        if (date.Year < 2000 || date.Year > 2100)
            return BadRequest(new { message = "Geçerli bir 'date' parametresi gönderilmelidir (YYYY-AA-GG)." });

        var serviceExists = await _context.Services.AnyAsync(s => s.Id == serviceId);
        if (!serviceExists)
            return NotFound(new { message = $"ID={serviceId} olan hizmet bulunamadı." });

        var slots = await _patiCoreService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        return Ok(slots);
    }

    // üye sadece kendi hayvanını görebilir, admin ve veteriner hepsini
    [HttpGet("pets/{petId:int}/vaccinations")]
    [Authorize]
    [ProducesResponseType(typeof(PetVaccinationReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPetVaccinations(int petId)
    {
        var userId = _userManager.GetUserId(User);
        bool isPrivileged = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        var report = await _patiCoreService.GetPetVaccinationReportAsync(
            petId,
            ownerUserId: isPrivileged ? null : userId);

        if (report == null)
            return NotFound(new { message = "Evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok." });

        return Ok(report);
    }

    [HttpGet("reports/service-revenue")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<ServiceRevenueReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetServiceRevenueReport([FromQuery] int? clinicId)
    {
        var report = await _patiCoreService.GetServiceRevenueReportAsync(clinicId);
        return Ok(report);
    }

    [HttpPost("appointments")]
    [Authorize(Roles = "Uye")]
    [ProducesResponseType(typeof(AppointmentCreatedDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentApiRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // saat UTC gelirse (sonunda Z varsa) yerel saate çeviriyorum
        var appointmentDateTime = request.AppointmentDateTime.Kind == DateTimeKind.Utc
            ? request.AppointmentDateTime.ToLocalTime()
            : request.AppointmentDateTime;
        appointmentDateTime = DateTime.SpecifyKind(appointmentDateTime, DateTimeKind.Unspecified);

        var userId = _userManager.GetUserId(User)!;
        var result = await _patiCoreService.CreateAppointmentAsync(
            userId,
            request.PetId,
            request.VeterinarianId,
            request.ServiceId,
            appointmentDateTime);

        if (!result.Success || result.Appointment == null)
            return BadRequest(new { message = result.Message });

        var app = result.Appointment;
        var dto = new AppointmentCreatedDto
        {
            Id = app.Id,
            PetId = app.PetId,
            VeterinarianId = app.VeterinarianId,
            ServiceId = app.ServiceId,
            AppointmentDateTime = app.AppointmentDateTime,
            DurationMinutes = app.DurationMinutes,
            Price = app.Price,
            Status = app.Status.ToString()
        };

        return CreatedAtAction(nameof(GetAvailableAppointments), new { id = dto.Id }, dto);
    }
}
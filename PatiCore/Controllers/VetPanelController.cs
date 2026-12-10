using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;
using PatiCore.Models.ViewModels;
using PatiCore.Services;

namespace PatiCore.Controllers;

[Authorize(Roles = "Veteriner,Admin")]
public class VetPanelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPatiCoreService _patiCoreService;

    public VetPanelController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IPatiCoreService patiCoreService)
    {
        _context = context;
        _userManager = userManager;
        _patiCoreService = patiCoreService;
    }

    // READ: Hekimin kendi randevuları (Admin ise tüm kliniklerin randevuları)
    [HttpGet]
    public async Task<IActionResult> Index(AppointmentStatus? status, int? clinicId)
    {
        var userId = _userManager.GetUserId(User)!;
        bool isAdmin = User.IsInRole("Admin");

        var query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .AsQueryable();

        if (isAdmin)
        {
            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);
            ViewBag.SelectedClinicId = clinicId;

            if (clinicId.HasValue)
            {
                query = query.Where(a => a.Veterinarian!.ClinicId == clinicId.Value);
            }
        }
        else
        {
            var vet = await _context.Veterinarians
                .Include(v => v.Clinic)
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (vet == null)
            {
                TempData["Error"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı.";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.VetProfile = vet;
            query = query.Where(a => a.VeterinarianId == vet.Id);
        }

        // Özet sayaçlar (filtre öncesi)
        var allScoped = await query.ToListAsync();
        ViewBag.PendingCount = allScoped.Count(a => a.Status == AppointmentStatus.Pending);
        ViewBag.ApprovedCount = allScoped.Count(a => a.Status == AppointmentStatus.Approved);
        ViewBag.CompletedCount = allScoped.Count(a => a.Status == AppointmentStatus.Completed);
        ViewBag.SelectedStatus = status;

        var filtered = status.HasValue
            ? allScoped.Where(a => a.Status == status.Value).ToList()
            : allScoped;

        var ownerIds = filtered
            .Where(a => a.Pet != null)
            .Select(a => a.Pet!.OwnerId)
            .Distinct()
            .ToList();

        var owners = await _context.Users
            .Where(u => ownerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        var items = filtered
            .OrderBy(a => a.Status == AppointmentStatus.Pending ? 0 :
                          a.Status == AppointmentStatus.Approved ? 1 : 2)
            .ThenByDescending(a => a.AppointmentDateTime)
            .Select(a => new VetAppointmentItemViewModel
            {
                Id = a.Id,
                AppointmentDateTime = a.AppointmentDateTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status,
                ExaminationNote = a.ExaminationNote,
                PetId = a.PetId,
                PetName = a.Pet?.Name ?? "-",
                PetSpeciesBreed = a.Pet != null ? $"{a.Pet.Species} / {a.Pet.Breed}" : "-",
                OwnerName = (a.Pet != null && owners.TryGetValue(a.Pet.OwnerId, out var ownerName)) ? ownerName : "-",
                ServiceName = a.Service?.Name ?? "-",
                VeterinarianName = a.Veterinarian?.FullName ?? "-",
                ClinicName = a.Veterinarian?.Clinic?.Name ?? "-"
            })
            .ToList();

        return View(items);
    }

    // POST: Bekleyen randevuyu onayla
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        bool isAdmin = User.IsInRole("Admin");

        var result = await _patiCoreService.ChangeAppointmentStatusAsync(
            id, userId, isAdmin, AppointmentStatus.Approved);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: Bekleyen randevuyu reddet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        bool isAdmin = User.IsInRole("Admin");

        var result = await _patiCoreService.ChangeAppointmentStatusAsync(
            id, userId, isAdmin, AppointmentStatus.Rejected);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: Muayene notu girme ve randevuyu tamamlama ekranı
    [HttpGet]
    public async Task<IActionResult> Examine(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User)!;
        bool isAdmin = User.IsInRole("Admin");

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Vaccinations)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null || appointment.Pet == null) return NotFound();

        if (!isAdmin && appointment.Veterinarian?.UserId != userId)
            return NotFound();

        if (appointment.Status != AppointmentStatus.Approved && appointment.Status != AppointmentStatus.Completed)
        {
            TempData["Error"] = "Muayene notu yalnızca onaylanmış veya tamamlanmış randevular için girilebilir.";
            return RedirectToAction(nameof(Index));
        }

        var owner = await _context.Users.FindAsync(appointment.Pet.OwnerId);

        var pastAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .Where(a => a.PetId == appointment.PetId &&
                        a.Id != appointment.Id &&
                        a.Status == AppointmentStatus.Completed)
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        var model = new ExamineAppointmentViewModel
        {
            AppointmentId = appointment.Id,
            AppointmentDateTime = appointment.AppointmentDateTime,
            DurationMinutes = appointment.DurationMinutes,
            Status = appointment.Status,
            PetName = appointment.Pet.Name,
            PetSpeciesBreed = $"{appointment.Pet.Species} / {appointment.Pet.Breed}",
            PetBirthDate = appointment.Pet.BirthDate,
            PetWeight = appointment.Pet.Weight,
            OwnerName = owner?.FullName ?? "-",
            ServiceName = appointment.Service?.Name ?? "-",
            VeterinarianName = appointment.Veterinarian?.FullName ?? "-",
            ClinicName = appointment.Veterinarian?.Clinic?.Name ?? "-",
            ExaminationNote = appointment.ExaminationNote ?? string.Empty,
            PetVaccinations = appointment.Pet.Vaccinations
                .OrderByDescending(v => v.AdministeredDate)
                .ToList(),
            PastAppointments = pastAppointments
        };

        return View(model);
    }

    // POST: Muayene notunu kaydet ve randevuyu tamamla
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Examine(ExamineAppointmentViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;
        bool isAdmin = User.IsInRole("Admin");

        if (!ModelState.IsValid)
        {
            // Hataları sessizce yutmak yerine kullanıcıya göster (_Layout TempData["Error"] mesajını gösterir)
            TempData["Error"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Examine), new { id = model.AppointmentId });
        }

        var result = await _patiCoreService.CompleteAppointmentAsync(
            model.AppointmentId, userId, isAdmin, model.ExaminationNote);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
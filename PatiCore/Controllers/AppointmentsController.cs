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

[Authorize(Roles = "Uye")]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPatiCoreService _patiCoreService;

    public AppointmentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IPatiCoreService patiCoreService)
    {
        _context = context;
        _userManager = userManager;
        _patiCoreService = patiCoreService;
    }

    // READ: Giriş yapan üyenin tüm randevuları
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var appointments = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .Where(a => a.Pet!.OwnerId == userId)
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        return View(appointments);
    }

    // READ: Randevu detayı ve muayene notu (Sadece kendi randevusu)
    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

        if (appointment == null) return NotFound();

        return View(appointment);
    }

    // CREATE (GET): Yeni randevu formu
    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var userId = _userManager.GetUserId(User)!;
        var hasPets = await _context.Pets.AnyAsync(p => p.OwnerId == userId);

        if (!hasPets)
        {
            TempData["Error"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var model = new AppointmentFormViewModel
        {
            PetId = petId ?? 0,
            AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        await PopulateDropdownsAsync(userId, model);
        return View(model);
    }

    // CREATE (POST): Randevuyu doğrula ve oluştur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(userId, model);
            return View(model);
        }

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        var result = await _patiCoreService.CreateAppointmentAsync(
            userId, model.PetId, model.VeterinarianId, model.ServiceId, appointmentDateTime);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateDropdownsAsync(userId, model);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET): Bekleyen randevuyu düzenle
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User)!;
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

        if (appointment == null) return NotFound();

        if (appointment.Status != AppointmentStatus.Pending)
        {
            TempData["Error"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ClinicId = appointment.Veterinarian?.ClinicId ?? 0,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(appointment.AppointmentDateTime),
            AppointmentTime = TimeOnly.FromDateTime(appointment.AppointmentDateTime)
        };

        await PopulateDropdownsAsync(userId, model);
        return View(model);
    }

    // UPDATE (POST): Bekleyen randevuyu güncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(userId, model);
            return View(model);
        }

        var appointmentDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        var result = await _patiCoreService.UpdatePendingAppointmentAsync(
            id, userId, model.PetId, model.VeterinarianId, model.ServiceId, appointmentDateTime);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateDropdownsAsync(userId, model);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
    // POST: Randevuyu iptal et (Kaydı silmeden durumunu 'İptal Edildi' yapar)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _patiCoreService.CancelAppointmentAsync(id, userId);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
    // DELETE (GET): Bekleyen randevu silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

        if (appointment == null) return NotFound();

        return View(appointment);
    }

    // DELETE (POST): Randevuyu sil
    // DELETE (POST): Randevu kaydını kalıcı olarak sil
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

        if (appointment == null) return NotFound();

        if (appointment.Status == AppointmentStatus.Completed)
        {
            TempData["Error"] = "Tamamlanmış muayene kayıtları silinemez.";
            return RedirectToAction(nameof(Index));
        }

        if (appointment.Status == AppointmentStatus.Approved)
        {
            TempData["Error"] = "Onaylanmış randevular doğrudan silinemez; önce 'İptal Et' seçeneğini kullanmalısınız.";
            return RedirectToAction(nameof(Index));
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Randevu kaydı sistemden silindi.";
        return RedirectToAction(nameof(Index));
    }

    // AJAX: Seçilen kliniğe ait hizmetleri ve hekimleri getir
    [HttpGet]
    public async Task<IActionResult> GetClinicOptions(int clinicId)
    {
        var services = await _context.Services
            .Where(s => s.ClinicId == clinicId)
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                id = s.Id,
                name = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
            })
            .ToListAsync();

        var vets = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Where(v => v.ClinicId == clinicId)
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                id = v.Id,
                name = $"{v.FullName} — {v.Specialization}",
                serviceIds = v.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
            })
            .ToListAsync();

        return Json(new { services, vets });
    }

    // AJAX: Seçilen hizmet, tarih ve hekim için uygun saat dilimlerini getir
    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateOnly date, int? veterinarianId)
    {
        var slots = await _patiCoreService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);

        var result = slots.Select(s => new
        {
            veterinarianId = s.VeterinarianId,
            veterinarianName = s.VeterinarianName,
            startTime = s.StartTime.ToString("HH:mm"),
            endTime = s.EndTime.ToString("HH:mm")
        });

        return Json(result);
    }

    private async Task PopulateDropdownsAsync(string userId, AppointmentFormViewModel model)
    {
        var pets = await _context.Pets.Where(p => p.OwnerId == userId).OrderBy(p => p.Name).ToListAsync();
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();

        ViewBag.Pets = new SelectList(pets, "Id", "Name", model.PetId);
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", model.ClinicId);

        var services = model.ClinicId > 0
            ? await _context.Services.Where(s => s.ClinicId == model.ClinicId).OrderBy(s => s.Name).ToListAsync()
            : new List<Service>();

        var vets = model.ClinicId > 0
            ? await _context.Veterinarians
                .Where(v => v.ClinicId == model.ClinicId &&
                            (model.ServiceId == 0 || v.VeterinarianServices.Any(vs => vs.ServiceId == model.ServiceId)))
                .OrderBy(v => v.FullName)
                .ToListAsync()
            : new List<Veterinarian>();

        ViewBag.Services = new SelectList(
            services.Select(s => new { s.Id, Text = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)" }),
            "Id", "Text", model.ServiceId);

        ViewBag.Veterinarians = new SelectList(
            vets.Select(v => new { v.Id, Text = $"{v.FullName} — {v.Specialization}" }),
            "Id", "Text", model.VeterinarianId);
    }
}
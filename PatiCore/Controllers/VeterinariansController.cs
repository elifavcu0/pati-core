using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;
using PatiCore.Models.ViewModels;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // READ: Tüm veteriner hekimleri listele (Kliniğe göre filtreleme destekli)
    [HttpGet]
    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);
        ViewBag.SelectedClinicId = clinicId;

        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        var vets = await query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.FullName)
            .ToListAsync();

        return View(vets);
    }

    // READ: Veteriner hekim detayı, hizmetleri ve çalışma saatleri
    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        var availabilities = await _context.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == vet.Id && a.IsAvailable)
            .ToListAsync();

        ViewBag.Availabilities = availabilities
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ToList();

        return View(vet);
    }

    // CREATE (GET): Yeni hekim ekleme formu
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateFormDropdownsAsync();
        return View(new VeterinarianCreateViewModel());
    }

    // CREATE (POST): Kullanıcı hesabı, hekim profili, hizmetler ve varsayılan müsaitlik oluştur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormDropdownsAsync(model.ClinicId);
            return View(model);
        }

        var clinic = await _context.Clinics.FindAsync(model.ClinicId);
        if (clinic == null)
        {
            ModelState.AddModelError("ClinicId", "Seçilen klinik bulunamadı.");
            await PopulateFormDropdownsAsync();
            return View(model);
        }

        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError("Email", "Bu e-posta adresi sistemde zaten kayıtlı.");
            await PopulateFormDropdownsAsync(model.ClinicId);
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true
        };

        var userResult = await _userManager.CreateAsync(user, model.Password);
        if (!userResult.Succeeded)
        {
            foreach (var error in userResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            await PopulateFormDropdownsAsync(model.ClinicId);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Veteriner");

        var vet = new Veterinarian
        {
            FullName = model.FullName,
            Specialization = model.Specialization,
            Bio = model.Bio,
            ClinicId = model.ClinicId,
            UserId = user.Id
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        // Yalnızca seçilen kliniğe ait geçerli hizmetleri eşleştir
        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == model.ClinicId && model.SelectedServiceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var serviceId in validServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        // Varsayılan hafta içi çalışma saatleri (kliniğin açılış-kapanış aralığında)
        DayOfWeek[] workDays =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday
        };

        foreach (var day in workDays)
        {
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet.Id,
                DayOfWeek = day,
                StartTime = clinic.OpeningTime,
                EndTime = clinic.ClosingTime,
                IsAvailable = true
            });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{vet.FullName}' sisteme eklendi. Çalışma saatlerini 'Müsaitlik' ekranından özelleştirebilirsiniz.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET): Hekim düzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        var model = new VeterinarianEditViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Email = vet.User?.Email,
            Specialization = vet.Specialization,
            Bio = vet.Bio,
            ClinicId = vet.ClinicId,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
        };

        await PopulateFormDropdownsAsync(vet.ClinicId);
        return View(model);
    }

    // UPDATE (POST): Hekim bilgilerini ve hizmet eşleşmelerini güncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateFormDropdownsAsync(model.ClinicId);
            return View(model);
        }

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        vet.FullName = model.FullName;
        vet.Specialization = model.Specialization;
        vet.Bio = model.Bio;
        vet.ClinicId = model.ClinicId;

        if (vet.User != null)
        {
            vet.User.FullName = model.FullName;
            await _userManager.UpdateAsync(vet.User);
        }

        // Eski hizmet eşleşmelerini temizle ve yeni kliniğe ait seçilenleri kaydet
        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);

        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == model.ClinicId && model.SelectedServiceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var serviceId in validServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{vet.FullName}' bilgileri ve hizmet eşleşmeleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // AVAILABILITY (GET): Haftalık çalışma saatlerini düzenleme ekranı
    [HttpGet]
    public async Task<IActionResult> Availability(int? id)
    {
        if (id == null) return NotFound();

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null || vet.Clinic == null) return NotFound();

        var existing = await _context.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == vet.Id)
            .ToListAsync();

        var orderedDays = new (DayOfWeek Day, string Name)[]
        {
            (DayOfWeek.Monday, "Pazartesi"),
            (DayOfWeek.Tuesday, "Salı"),
            (DayOfWeek.Wednesday, "Çarşamba"),
            (DayOfWeek.Thursday, "Perşembe"),
            (DayOfWeek.Friday, "Cuma"),
            (DayOfWeek.Saturday, "Cumartesi"),
            (DayOfWeek.Sunday, "Pazar")
        };

        var model = new VeterinarianAvailabilityViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.FullName,
            ClinicName = vet.Clinic.Name,
            ClinicOpeningTime = vet.Clinic.OpeningTime,
            ClinicClosingTime = vet.Clinic.ClosingTime,
            Days = orderedDays.Select(d =>
            {
                var record = existing.FirstOrDefault(x => x.DayOfWeek == d.Day);
                return new DayAvailabilityItem
                {
                    DayOfWeek = d.Day,
                    DayName = d.Name,
                    IsAvailable = record?.IsAvailable ?? false,
                    StartTime = record?.StartTime ?? vet.Clinic.OpeningTime,
                    EndTime = record?.EndTime ?? vet.Clinic.ClosingTime
                };
            }).ToList()
        };

        return View(model);
    }

    // AVAILABILITY (POST): Haftalık çalışma saatlerini kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Availability(VeterinarianAvailabilityViewModel model)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinarianId);

        if (vet == null || vet.Clinic == null) return NotFound();

        model.VeterinarianName = vet.FullName;
        model.ClinicName = vet.Clinic.Name;
        model.ClinicOpeningTime = vet.Clinic.OpeningTime;
        model.ClinicClosingTime = vet.Clinic.ClosingTime;

        for (int i = 0; i < model.Days.Count; i++)
        {
            var day = model.Days[i];
            if (!day.IsAvailable) continue;

            if (day.EndTime <= day.StartTime)
            {
                ModelState.AddModelError(string.Empty, $"{day.DayName}: Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }
            else if (day.StartTime < vet.Clinic.OpeningTime || day.EndTime > vet.Clinic.ClosingTime)
            {
                ModelState.AddModelError(string.Empty,
                    $"{day.DayName}: Çalışma saatleri klinik saatleri ({vet.Clinic.OpeningTime:HH:mm} - {vet.Clinic.ClosingTime:HH:mm}) içinde olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existingRecords = await _context.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == vet.Id)
            .ToListAsync();

        _context.VeterinarianAvailabilities.RemoveRange(existingRecords);

        foreach (var day in model.Days.Where(d => d.IsAvailable))
        {
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet.Id,
                DayOfWeek = day.DayOfWeek,
                StartTime = day.StartTime,
                EndTime = day.EndTime,
                IsAvailable = true
            });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{vet.FullName}' için haftalık müsaitlik saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (GET): Silme onay ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        ViewBag.HasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    // DELETE (POST): Veteriner hekimi ve bağlı giriş hesabını sil
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            TempData["Error"] = "Bu veteriner hekime ait geçmiş veya aktif randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var linkedUser = vet.User;
        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        if (linkedUser != null)
        {
            await _userManager.DeleteAsync(linkedUser);
        }

        TempData["Success"] = $"'{vet.FullName}' kaydı ve kullanıcı hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormDropdownsAsync(int? selectedClinicId = null)
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);
        ViewBag.AllServices = await _context.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }
}
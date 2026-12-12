using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;
using PatiCore.Services;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ClinicsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics.Include(c => c.Veterinarians).Include(c => c.Services).OrderBy(c => c.Name).ToListAsync();

        return View(clinics);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics.Include(c => c.Veterinarians).Include(c => c.Services).FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        return View(clinic);
    }

    public IActionResult Create()
    {
        return View(new Clinic
        {
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Address,Phone,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
        {
            ModelState.AddModelError("ClosingTime", "Kapanış saati açılış saatinden sonra olmalıdır. ");
        }

        if (!ModelState.IsValid) return View(clinic);

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{clinic.Name}' kliniği başarıyla eklendi!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Address,Phone,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (id != clinic.Id) return NotFound();

        if (clinic.ClosingTime <= clinic.OpeningTime)
        {
            ModelState.AddModelError("ClosingTime", "Kapanış saati açılış saatinden sonra olmalıdır. ");
        }

        if (!ModelState.IsValid) return View(clinic);

        try
        {
            _context.Update(clinic);

            // klinik saati değişince hekimlerin saatleri dışarıda kalmasın
            var availabilities = await _context.VeterinarianAvailabilities
                .Where(a => a.Veterinarian!.ClinicId == clinic.Id)
                .ToListAsync();
            AvailabilityHelper.FitToClinicHours(_context, availabilities, clinic.OpeningTime, clinic.ClosingTime);

            await _context.SaveChangesAsync();
            TempData["Success"] = $"'{clinic.Name}' bilgileri güncellendi.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Clinics.AnyAsync(e => e.Id == clinic.Id))
            {
                return NotFound();
            }
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics
            .Include(c => c.Veterinarians)
            .Include(c => c.Services)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        ViewBag.HasAppointments = await _context.Appointments
            .AnyAsync(a => a.Veterinarian!.ClinicId == id || a.Service!.ClinicId == id);

        return View(clinic);
    }

    // klinik silinince hekimleri, hizmetleri ve hekim hesapları da siliniyor
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Veterinarians).ThenInclude(v => v.User)
            .Include(c => c.Services).ThenInclude(s => s.VeterinarianServices)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.Veterinarian!.ClinicId == id || a.Service!.ClinicId == id);

        if (hasAppointments)
        {
            TempData["Error"] = "Bu kliniğe ait geçmiş veya aktif randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var linkedUsers = clinic.Veterinarians
            .Where(v => v.User != null)
            .Select(v => v.User!)
            .ToList();

        // bir yerde hata olursa hiçbir şey silinmesin diye transaction kullandım
        await using var transaction = await _context.Database.BeginTransactionAsync();

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();

        foreach (var user in linkedUsers)
        {
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "Hekim giriş hesapları silinemediği için klinik silinmedi.";
                return RedirectToAction(nameof(Index));
            }
        }

        await transaction.CommitAsync();

        TempData["Success"] = $"'{clinic.Name}' kliniği ve bağlı tüm hekim/hizmet kayıtları silindi.";
        return RedirectToAction(nameof(Index));
    }
}
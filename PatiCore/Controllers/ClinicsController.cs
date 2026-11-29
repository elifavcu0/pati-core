using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;
    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Tüm klinikleri listele
    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics.Include(c => c.Veterinarians).Include(c => c.Services).OrderBy(c => c.Name).ToListAsync();

        return View(clinics);
    }

    //Tek bir kliniğin detaylarını, hekimlerini ve hizmetlerini göster.
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics.Include(c => c.Veterinarians).Include(c => c.Services).FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        return View(clinic);
    }

    //Yeni klnik formu (GET)
    public IActionResult Create()
    {
        return View(new Clinic
        {
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        });
    }

    //Yeni klinik formu (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Clinic clinic)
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

    //Klinik düzenleme formu (GET)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        return View(clinic);
    }

    //Klinik düzenleme (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Clinic clinic)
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

    // DELETE (GET): Silme onay ekranı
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

    // DELETE (POST): Kliniği ve bağlı hekim/hizmetleri tek seferde sil
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Veterinarians)
            .Include(c => c.Services)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null) return NotFound();

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.Veterinarian!.ClinicId == id || a.Service!.ClinicId == id);

        if (hasAppointments)
        {
            TempData["Error"] = "Bu kliniğe ait geçmiş veya aktif randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{clinic.Name}' kliniği ve bağlı tüm hekim/hizmet kayıtları silindi.";
        return RedirectToAction(nameof(Index));
    }
}
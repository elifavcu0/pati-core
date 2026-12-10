using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;
    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    //Hizmetleri listele
    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();

        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);

        ViewBag.SelectedClinicId = clinicId;

        var query = _context.Services.Include(s => s.Clinic).Include(s => s.VeterinarianServices).AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        var services = await query.OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name).ToListAsync();

        return View(services);
    }
    // Hizmet detayı
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.Include(s => s.Clinic).Include(s => s.VeterinarianServices).ThenInclude(vs => vs.Veterinarian).FirstOrDefaultAsync(s => s.Id == id);

        if (service == null) return NotFound();

        return View(service);
    }
    // Yeni hizmet formu GET
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsDropdownAsync();
        return View(new Service { DurationMinutes = 30 });
    }

    // Yeni hizmet formu POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service service)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{service.Name}' hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Update GET
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        await PopulateClinicsDropdownAsync(service.ClinicId);
        return View(service);
    }
    // Update POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service service)
    {
        if (id != service.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        try
        {
            _context.Update(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"'{service.Name}' hizmeti başarıyla güncellendi.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Services.AnyAsync(e => e.Id == service.Id))
            {
                return NotFound();
            }
            throw;
        }
        return RedirectToAction(nameof(Index));
    }
    //Delete GET (silme ekran onayı)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == id);

        if (service == null) return NotFound();

        ViewBag.HasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);

        return View(service);
    }

    //Delete POST
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            TempData["Error"] = "Bu hizmete ait geçmiş veya aktif randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{service.Name}' hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsDropdownAsync(int? selectedClinicId = null)
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);
    }
}
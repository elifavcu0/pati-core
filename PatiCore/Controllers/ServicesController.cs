using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.Include(s => s.Clinic).Include(s => s.VeterinarianServices).ThenInclude(vs => vs.Veterinarian).FirstOrDefaultAsync(s => s.Id == id);

        if (service == null) return NotFound();

        return View(service);
    }
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsDropdownAsync();
        return View(new Service { DurationMinutes = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,DurationMinutes,Price,ClinicId")] Service service)
    {
        await ValidateClinicAsync(service.ClinicId);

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

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        await PopulateClinicsDropdownAsync(service.ClinicId);
        return View(service);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DurationMinutes,Price,ClinicId")] Service service)
    {
        if (id != service.Id) return NotFound();

        var oldClinicId = await _context.Services
            .Where(s => s.Id == id)
            .Select(s => (int?)s.ClinicId)
            .FirstOrDefaultAsync();
        if (oldClinicId == null) return NotFound();

        await ValidateClinicAsync(service.ClinicId);

        bool clinicChanged = oldClinicId != service.ClinicId;
        if (clinicChanged && await _context.Appointments.AnyAsync(a => a.ServiceId == id))
        {
            ModelState.AddModelError("ClinicId", "Bu hizmete ait randevu kayıtları olduğu için kliniği değiştirilemez.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(service.ClinicId);
            return View(service);
        }

        try
        {
            _context.Update(service);

            // hizmet başka kliniğe geçtiyse eski klinikteki hekimler artık veremez
            if (clinicChanged)
            {
                var oldLinks = await _context.VeterinarianServices
                    .Where(vs => vs.ServiceId == id && vs.Veterinarian!.ClinicId != service.ClinicId)
                    .ToListAsync();
                _context.VeterinarianServices.RemoveRange(oldLinks);
            }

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
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == id);

        if (service == null) return NotFound();

        ViewBag.HasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);

        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.Include(s => s.VeterinarianServices).FirstOrDefaultAsync(s => s.Id == id);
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

    private async Task ValidateClinicAsync(int clinicId)
    {
        // klinik hiç seçilmediyse hata zaten var, ikinci kez eklemeyelim
        if (ModelState.GetFieldValidationState("ClinicId") == ModelValidationState.Invalid) return;

        if (!await _context.Clinics.AnyAsync(c => c.Id == clinicId))
            ModelState.AddModelError("ClinicId", "Seçilen klinik bulunamadı.");
    }

    private async Task PopulateClinicsDropdownAsync(int? selectedClinicId = null)
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);
    }
}
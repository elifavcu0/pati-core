using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Controllers;

[Authorize(Roles = "Uye")]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // petId gelirse sadece o hayvanın aşıları
    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        var userId = _userManager.GetUserId(User);

        var userPets = await _context.Pets
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.Pets = new SelectList(userPets, "Id", "Name", petId);
        ViewBag.SelectedPetId = petId;

        var query = _context.Vaccinations
            .Include(v => v.Pet)
            .Where(v => v.Pet!.OwnerId == userId)
            .AsQueryable();

        if (petId.HasValue)
        {
            query = query.Where(v => v.PetId == petId.Value);
        }

        var vaccinations = await query
            .OrderBy(v => v.NextDueDate ?? DateOnly.MaxValue)
            .ThenByDescending(v => v.AdministeredDate)
            .ToListAsync();

        return View(vaccinations);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var userId = _userManager.GetUserId(User);
        var userPets = await _context.Pets
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        if (!userPets.Any())
        {
            TempData["Error"] = "Aşı kaydı ekleyebilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        ViewBag.Pets = new SelectList(userPets, "Id", "Name", petId);

        return View(new Vaccination
        {
            PetId = petId ?? userPets.First().Id,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today),
            NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PetId,VaccineName,AdministeredDate,NextDueDate,Notes")] Vaccination vaccination)
    {
        var userId = _userManager.GetUserId(User);

        // başkasının hayvanına aşı eklenmesin
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == vaccination.PetId && p.OwnerId == userId);

        if (pet == null)
        {
            return NotFound();
        }

        if (vaccination.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("AdministeredDate", "Aşının yapıldığı tarih bugünden ileri bir tarih olamaz.");
        }

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value <= vaccination.AdministeredDate)
{
    ModelState.AddModelError("NextDueDate", "Bir sonraki doz tarihi, aşının yapıldığı tarihten en az 1 gün sonra olmalıdır.");
}

        if (!ModelState.IsValid)
        {
            var userPets = await _context.Pets.Where(p => p.OwnerId == userId).OrderBy(p => p.Name).ToListAsync();
            ViewBag.Pets = new SelectList(userPets, "Id", "Name", vaccination.PetId);
            return View(vaccination);
        }

        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{pet.Name}' için '{vaccination.VaccineName}' kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = pet.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);

        if (vaccination == null) return NotFound();

        return View(vaccination);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VaccineName,AdministeredDate,NextDueDate,Notes")] Vaccination formModel)
    {
        if (id != formModel.Id) return NotFound();

        var userId = _userManager.GetUserId(User);
        var existingVaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);

        if (existingVaccination == null) return NotFound();

        if (formModel.AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("AdministeredDate", "Aşının yapıldığı tarih bugünden ileri bir tarih olamaz.");
        }

if (formModel.NextDueDate.HasValue && formModel.NextDueDate.Value <= formModel.AdministeredDate)
{
    ModelState.AddModelError("NextDueDate", "Bir sonraki doz tarihi, aşının yapıldığı tarihten en az 1 gün sonra olmalıdır.");
}

        if (!ModelState.IsValid)
        {
            formModel.Pet = existingVaccination.Pet;
            return View(formModel);
        }

        existingVaccination.VaccineName = formModel.VaccineName;
        existingVaccination.AdministeredDate = formModel.AdministeredDate;
        existingVaccination.NextDueDate = formModel.NextDueDate;
        existingVaccination.Notes = formModel.Notes;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{existingVaccination.VaccineName}' kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = existingVaccination.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);

        if (vaccination == null) return NotFound();

        return View(vaccination);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == userId);

        if (vaccination == null) return NotFound();

        int petId = vaccination.PetId;
        _context.Vaccinations.Remove(vaccination);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{vaccination.VaccineName}' kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}
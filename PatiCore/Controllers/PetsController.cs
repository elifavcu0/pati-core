using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Controllers;

[Authorize(Roles = "Uye")]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;

    public PetsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
    }

    // READ: Giriş yapan üyenin kendi evcil hayvanlarını listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var pets = await _context.Pets
            .Where(p => p.OwnerId == userId)
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(pets);
    }

    // READ: Hayvan detayı, aşı takvimi ve muayene geçmişi (Sadece kendi hayvanı)
    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);

        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
                    .ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (pet == null) return NotFound();

        return View(pet);
    }

    // CREATE (GET): Yeni evcil hayvan ekleme formu
    [HttpGet]
    public IActionResult Create()
    {
        return View(new Pet
        {
            BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1))
        });
    }

    // CREATE (POST): Yeni evcil hayvan kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet, IFormFile? photoFile)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        // OwnerId formdan değil, güvenli şekilde oturum açan kullanıcıdan alınır
        pet.OwnerId = userId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("BirthDate", "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (photoFile != null && photoFile.Length > 0)
        {
            var (isValid, errorMessage, savedPath) = await SavePetPhotoAsync(photoFile);
            if (!isValid)
            {
                ModelState.AddModelError("photoFile", errorMessage!);
            }
            else
            {
                pet.PhotoUrl = savedPath;
            }
        }

        if (!ModelState.IsValid)
            return View(pet);

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{pet.Name}' başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET): Evcil hayvan düzenleme formu (Sadece kendi hayvanı)
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (pet == null) return NotFound();

        return View(pet);
    }

    // UPDATE (POST): Evcil hayvan bilgilerini güncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet formModel, IFormFile? photoFile)
    {
        if (id != formModel.Id) return NotFound();

        var userId = _userManager.GetUserId(User);
        var existingPet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (existingPet == null) return NotFound();

        ModelState.Remove(nameof(Pet.OwnerId));

        if (formModel.BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("BirthDate", "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (photoFile != null && photoFile.Length > 0)
        {
            var (isValid, errorMessage, savedPath) = await SavePetPhotoAsync(photoFile);
            if (!isValid)
            {
                ModelState.AddModelError("photoFile", errorMessage!);
            }
            else
            {
                DeletePhysicalPhoto(existingPet.PhotoUrl);
                existingPet.PhotoUrl = savedPath;
            }
        }

        if (!ModelState.IsValid)
        {
            formModel.PhotoUrl = existingPet.PhotoUrl;
            return View(formModel);
        }

        existingPet.Name = formModel.Name;
        existingPet.Species = formModel.Species;
        existingPet.Breed = formModel.Breed;
        existingPet.BirthDate = formModel.BirthDate;
        existingPet.Weight = formModel.Weight;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{existingPet.Name}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (GET): Silme onay ekranı (Sadece kendi hayvanı)
    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (pet == null) return NotFound();

        ViewBag.HasAppointments = pet.Appointments.Any();
        return View(pet);
    }

    // DELETE (POST): Evcil hayvanı sil
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var pet = await _context.Pets
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (pet == null) return NotFound();

        if (pet.Appointments.Any())
        {
            TempData["Error"] = "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        DeletePhysicalPhoto(pet.PhotoUrl);
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{pet.Name}' kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<(bool IsValid, string? ErrorMessage, string? SavedPath)> SavePetPhotoAsync(IFormFile file)
    {
        const long maxFileSize = 5 * 1024 * 1024; // 5 MB
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        if (file.Length > maxFileSize)
            return (false, "Fotoğraf boyutu en fazla 5 MB olabilir.", null);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
            return (false, "Yalnızca JPG, PNG veya WEBP formatında resim yükleyebilirsiniz.", null);

        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return (true, null, $"/uploads/pets/{uniqueFileName}");
    }

    private void DeletePhysicalPhoto(string? photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl)) return;

        var relativePath = photoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
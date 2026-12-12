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

    // aşılar ve randevular da aynı sayfada gösteriliyor
    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var userId = _userManager.GetUserId(User);

        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
                    .ThenInclude(s => s!.Clinic)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        if (pet == null) return NotFound();

        return View(pet);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Pet
        {
            BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Species,Breed,BirthDate,Weight")] Pet pet, IFormFile? photoFile)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        // sahibi formdan almıyorum, giriş yapan kullanıcı neyse o
        pet.OwnerId = userId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (pet.BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError("BirthDate", "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (photoFile != null && photoFile.Length > 0)
        {
            var errorMessage = await ValidatePetPhotoAsync(photoFile);
            if (errorMessage != null)
                ModelState.AddModelError("photoFile", errorMessage);
        }

        if (!ModelState.IsValid)
            return View(pet);

        // form hatalıysa fotoğraf boşuna kaydedilmesin diye en sonda
        if (photoFile != null && photoFile.Length > 0)
            pet.PhotoUrl = await SavePetPhotoAsync(photoFile);

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"'{pet.Name}' başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Species,Breed,BirthDate,Weight")] Pet formModel, IFormFile? photoFile)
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
            var errorMessage = await ValidatePetPhotoAsync(photoFile);
            if (errorMessage != null)
                ModelState.AddModelError("photoFile", errorMessage);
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

        // eski fotoğrafı kayıt bittikten sonra siliyorum
        string? oldPhotoUrl = null;
        if (photoFile != null && photoFile.Length > 0)
        {
            oldPhotoUrl = existingPet.PhotoUrl;
            existingPet.PhotoUrl = await SavePetPhotoAsync(photoFile);
        }

        await _context.SaveChangesAsync();
        DeletePhysicalPhoto(oldPhotoUrl);

        TempData["Success"] = $"'{existingPet.Name}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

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

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        DeletePhysicalPhoto(pet.PhotoUrl);

        TempData["Success"] = $"'{pet.Name}' kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // sorun yoksa null dönüyor
    private static async Task<string?> ValidatePetPhotoAsync(IFormFile file)
    {
        const long maxFileSize = 5 * 1024 * 1024; // 5 MB
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        if (file.Length > maxFileSize)
            return "Fotoğraf boyutu en fazla 5 MB olabilir.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
            return "Yalnızca JPG, PNG veya WEBP formatında resim yükleyebilirsiniz.";

        // uzantısı .jpg yapılmış başka dosyalar yüklenmesin diye ilk baytlara bakıyorum
        var header = new byte[12];
        using var stream = file.OpenReadStream();
        var length = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);

        bool isJpeg = length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        bool isPng = length >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        bool isWebp = length >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8);

        return isJpeg || isPng || isWebp ? null : "Seçilen dosya geçerli bir resim değil.";
    }

    private async Task<string> SavePetPhotoAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return $"/uploads/pets/{uniqueFileName}";
    }

    private void DeletePhysicalPhoto(string? photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl)) return;

        // sadece dosya adını alıyorum, uploads/pets dışından bir şey silinmesin
        var fullPath = Path.Combine(_environment.WebRootPath, "uploads", "pets", Path.GetFileName(photoUrl));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
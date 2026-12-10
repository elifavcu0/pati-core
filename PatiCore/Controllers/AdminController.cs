using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.ClinicCount = await _context.Clinics.CountAsync();
        ViewBag.ServiceCount = await _context.Services.CountAsync();
        ViewBag.VeterinarianCount = await _context.Veterinarians.CountAsync();
        ViewBag.PetCount = await _context.Pets.CountAsync();
        ViewBag.PendingAppointmentCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);

        return View();
    }
}
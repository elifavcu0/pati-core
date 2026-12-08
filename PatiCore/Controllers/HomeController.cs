using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models;

namespace PatiCore.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics
            .Include(c => c.Veterinarians)
            .Include(c => c.Services)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var services = await _context.Services
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .Take(6)
            .ToListAsync();

        var veterinarians = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        ViewBag.Clinics = clinics;
        ViewBag.Services = services;
        ViewBag.Veterinarians = veterinarians;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
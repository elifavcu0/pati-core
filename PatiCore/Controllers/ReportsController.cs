using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;

namespace PatiCore.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
        var services = await _context.Services.Include(s => s.Clinic).OrderBy(s => s.Name).ToListAsync();

        ViewBag.Clinics = new SelectList(clinics, "Id", "Name");
        ViewBag.Services = new SelectList(
            services.Select(s => new { s.Id, Text = $"{s.Name} ({s.Clinic?.Name})" }),
            "Id", "Text");

        return View();
    }
}
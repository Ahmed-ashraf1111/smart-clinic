using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using System.Diagnostics;

namespace SmartClinic.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Send the specialties to the page so the 3D body can filter them by region
        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.NameAr,
                s.Icon,
                Region = (int)s.BodyRegion
            })
            .ToListAsync();

        ViewBag.SpecialtiesJson = System.Text.Json.JsonSerializer.Serialize(specialties); ViewBag.DoctorsCount = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive); ViewBag.SpecialtiesCount = specialties.Count;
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
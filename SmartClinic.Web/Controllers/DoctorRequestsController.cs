using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    // Admin or staff with the ReviewDoctorRequests permission can open these pages
    [Authorize(Policy = Permissions.ReviewDoctorRequests)]
    public class DoctorRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DoctorRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Shows all doctors waiting for approval
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pending = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Pending)
                .OrderBy(d => d.CreatedAt)
                .ToListAsync();

            var list = pending
                .Select(d => new DoctorRequestItemViewModel
                {
                    Id = d.Id,
                    FullName = d.User?.FullName ?? string.Empty,
                    Email = d.User?.Email ?? string.Empty,
                    SpecialtyName = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" && !string.IsNullOrEmpty(d.Specialty?.NameAr)
                        ? d.Specialty!.NameAr
                        : d.Specialty?.Name ?? string.Empty,
                    Title = d.Title.ToString(),
                    LicenseNumber = d.LicenseNumber,
                    YearsOfExperience = d.YearsOfExperience,
                    CreatedAt = d.CreatedAt
                })
                .ToList();

            return View(list);
        }

        // Approves a doctor so patients can see the profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            return await ChangeStatusAsync(id, DoctorApprovalStatus.Approved, SmartClinic.Web.Resources.SharedResource.DoctorApproved);
        }

        // Rejects a doctor request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            return await ChangeStatusAsync(id, DoctorApprovalStatus.Rejected, SmartClinic.Web.Resources.SharedResource.DoctorRejected);
        }

        private async Task<IActionResult> ChangeStatusAsync(int id, DoctorApprovalStatus status, string message)
        {
            var doctor = await _context.Doctors.FindAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            doctor.ApprovalStatus = status;
            await _context.SaveChangesAsync();

            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    // Admin or staff with the ManageDoctors permission can open these pages
    [Authorize(Policy = Permissions.ManageDoctors)]
    public class ManageDoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ManageDoctorsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Shows all approved doctors with the status of their account
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .OrderBy(d => d.Id)
                .ToListAsync();

            var list = doctors
                .Select(d => new ManageDoctorItemViewModel
                {
                    DoctorId = d.Id,
                    UserId = d.UserId,
                    FullName = d.User?.FullName ?? string.Empty,
                    Email = d.User?.Email ?? string.Empty,
                    SpecialtyName = d.Specialty?.Name ?? string.Empty,
                    SpecialtyNameAr = d.Specialty?.NameAr ?? string.Empty,
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount,
                    IsActive = d.User?.IsActive ?? false
                })
                .ToList();

            return View(list);
        }

        // Turns a doctor account on or off instead of deleting it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Doctor))
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["Success"] = user.IsActive ? SmartClinic.Web.Resources.SharedResource.DoctorAccountActivated : SmartClinic.Web.Resources.SharedResource.DoctorAccountDeactivated;
            return RedirectToAction(nameof(Index));
        }
    }
}
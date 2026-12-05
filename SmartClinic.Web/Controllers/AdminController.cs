using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;
using System.Security.Claims;

namespace SmartClinic.Web.Controllers
{
    // Only the admin can open these pages
    [Authorize(Roles = AppRoles.Admin)]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SmartClinic.Web.Data.ApplicationDbContext _context;

        public AdminController(UserManager<ApplicationUser> userManager, SmartClinic.Web.Data.ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Shows the page to create a staff account
        [HttpGet]
        public IActionResult CreateStaff()
        {
            return View(new CreateStaffViewModel());
        }

        // Creates a staff account with a temporary password and the chosen permissions
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStaff(CreateStaffViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                MustChangePassword = true
            };

            var result = await _userManager.CreateAsync(user, model.TemporaryPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, AppRoles.Staff);

            // Keep only permission names that really exist
            var claims = model.SelectedPermissions
                .Where(p => Permissions.All.Contains(p))
                .Distinct()
                .Select(p => new Claim(Permissions.ClaimType, p));

            await _userManager.AddClaimsAsync(user, claims);

            TempData["Success"] = SmartClinic.Web.Resources.SharedResource.StaffCreated;
            return RedirectToAction(nameof(StaffList));
        }

        // Shows the admin dashboard with the main numbers of the clinic
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel
            {
                ApprovedDoctors = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Approved),
                PendingDoctorRequests = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Pending),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ConfirmedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed),
                OpenComplaints = await _context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open)
            };

            return View(model);
        }

        // Returns only the stat cards, used by the dashboard to refresh the numbers without a reload
        [HttpGet]
        public async Task<IActionResult> Stats()
        {
            var model = new AdminDashboardViewModel
            {
                ApprovedDoctors = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Approved),
                PendingDoctorRequests = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Pending),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ConfirmedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed),
                OpenComplaints = await _context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open)
            };

            return PartialView("_DashboardStats", model);
        }

        // Shows all staff accounts with their permissions and status
        [HttpGet]
        public async Task<IActionResult> StaffList()
        {
            var staffUsers = await _userManager.GetUsersInRoleAsync(AppRoles.Staff);
            var list = new List<StaffListItemViewModel>();

            foreach (var user in staffUsers.OrderBy(u => u.FullName))
            {
                var claims = await _userManager.GetClaimsAsync(user);

                list.Add(new StaffListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    IsActive = user.IsActive,
                    Permissions = claims
                        .Where(c => c.Type == Permissions.ClaimType)
                        .Select(c => c.Value)
                        .ToList()
                });
            }

            return View(list);
        }

        // Shows the page to change the permissions of a staff account
        [HttpGet]
        public async Task<IActionResult> EditStaff(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
            {
                return NotFound();
            }

            var claims = await _userManager.GetClaimsAsync(user);

            var model = new EditStaffViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                SelectedPermissions = claims
                    .Where(c => c.Type == Permissions.ClaimType)
                    .Select(c => c.Value)
                    .ToList()
            };

            return View(model);
        }

        // Replaces the permissions of a staff account with the ticked ones
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStaff(EditStaffViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);

            if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
            {
                return NotFound();
            }

            var oldClaims = (await _userManager.GetClaimsAsync(user))
                .Where(c => c.Type == Permissions.ClaimType)
                .ToList();

            if (oldClaims.Any())
            {
                await _userManager.RemoveClaimsAsync(user, oldClaims);
            }

            // Keep only permission names that really exist
            var newClaims = model.SelectedPermissions
                .Where(p => Permissions.All.Contains(p))
                .Distinct()
                .Select(p => new Claim(Permissions.ClaimType, p))
                .ToList();

            if (newClaims.Any())
            {
                await _userManager.AddClaimsAsync(user, newClaims);
            }

            TempData["Success"] = SmartClinic.Web.Resources.SharedResource.StaffPermissionsUpdated;
            return RedirectToAction(nameof(StaffList));
        }

        // Turns a staff account on or off instead of deleting it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStaffActive(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);

            TempData["Success"] = user.IsActive ? SmartClinic.Web.Resources.SharedResource.StaffActivated : SmartClinic.Web.Resources.SharedResource.StaffDeactivated;
            return RedirectToAction(nameof(StaffList));
        }
    }
}
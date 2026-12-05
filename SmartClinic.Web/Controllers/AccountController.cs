using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> _hub;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
            Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> hub)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _context = context;
            _hub = hub;
        }

        // Shows the login page
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        // Checks the email and password, then signs the user in
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, SmartClinic.Web.Resources.SharedResource.InvalidLogin);
                return View(model);
            }

            if (!user.IsActive && await _userManager.CheckPasswordAsync(user, model.Password))
            {
                ModelState.AddModelError(string.Empty, SmartClinic.Web.Resources.SharedResource.AccountDeactivated);
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, SmartClinic.Web.Resources.SharedResource.InvalidLogin);
                return View(model);
            }

            // First login with a temporary password: force a password change
            if (user.MustChangePassword)
            {
                return RedirectToAction(nameof(ChangePassword));
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // Shows the change password page
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        // Changes the password and clears the MustChangePassword flag
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            // Refresh the sign in cookie so the user stays logged in
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = SmartClinic.Web.Resources.SharedResource.PasswordChanged;
            return RedirectToAction("Index", "Home");
        }

        // Shows the patient registration page
        [HttpGet]
        public IActionResult RegisterPatient()
        {
            return View(new RegisterPatientViewModel());
        }

        // Creates a patient account, gives it the Patient role, then signs it in
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterPatient(RegisterPatientViewModel model)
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
                PhoneNumber = model.PhoneNumber,
                DateOfBirth = model.DateOfBirth
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, AppRoles.Patient);
            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }

        // Shows the doctor registration page
        [HttpGet]
        public async Task<IActionResult> RegisterDoctor()
        {
            var model = new RegisterDoctorViewModel();
            await FillSpecialtiesAsync(model);
            return View(model);
        }

        // Creates a doctor account and profile, waiting for approval
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterDoctor(RegisterDoctorViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await FillSpecialtiesAsync(model);
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                DateOfBirth = model.DateOfBirth
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await FillSpecialtiesAsync(model);
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, AppRoles.Doctor);

            var doctor = new Doctor
            {
                UserId = user.Id,
                SpecialtyId = model.SpecialtyId!.Value,
                Title = model.Title!.Value,
                LicenseNumber = model.LicenseNumber,
                YearsOfExperience = model.YearsOfExperience,
                Bio = model.Bio
            };

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
            // Notify the admins and the staff who can review doctor requests
            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            var reviewers = await _userManager.GetUsersForClaimAsync(
                new System.Security.Claims.Claim(Permissions.ClaimType, Permissions.ReviewDoctorRequests));

            var recipientIds = admins.Select(u => u.Id)
                .Union(reviewers.Select(u => u.Id))
                .ToList();

            foreach (var recipientId in recipientIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.DoctorPendingApproval,
                    Title = "New doctor request",
                    Message = model.FullName + " registered as a doctor and is waiting for approval.",
                    Link = "/DoctorRequests",
                    TemplateKey = "Notif_DoctorRequest",
                    Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(model.FullName),
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            foreach (var recipientId in recipientIds)
            {
                await _hub.Clients.User(recipientId).SendAsync("ReceiveNotification", new
                {
                    title = "New doctor request",
                    message = model.FullName + " registered as a doctor and is waiting for approval.",
                    link = "/DoctorRequests"
                });
            }
            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }

        // Loads the specialties list for the dropdown, using the Arabic name when the page is Arabic
        private async Task FillSpecialtiesAsync(RegisterDoctorViewModel model)
        {
            var isArabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

            var specialties = await _context.Specialties
                .OrderBy(s => s.Name)
                .ToListAsync();

            model.Specialties = specialties
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = isArabic && !string.IsNullOrEmpty(s.NameAr) ? s.NameAr : s.Name
                })
                .ToList();
        }

        // Signs the user out
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // Shown when a logged in user is not allowed to open a page
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;
using System.Security.Claims;

namespace SmartClinic.Web.Controllers
{
    [Authorize(Roles = AppRoles.Patient)]
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> _userManager;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> _hub;

        public ReviewsController(ApplicationDbContext context, Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager, Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> hub)
        {
            _context = context;
            _userManager = userManager;
            _hub = hub;
        }

        // Shows the review form for a completed appointment of the logged in patient
        [HttpGet]
        public async Task<IActionResult> Create(int id)
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == id && a.PatientId == patientId && a.Status == AppointmentStatus.Completed)
                .Select(a => new ReviewFormViewModel
                {
                    AppointmentId = a.Id,
                    DoctorName = a.Doctor!.User!.FullName,
                    SpecialtyName = a.Doctor.Specialty!.Name,
                    SpecialtyNameAr = a.Doctor.Specialty.NameAr,
                    AppointmentDate = a.AppointmentDate
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return NotFound();
            }

            var alreadyReviewed = await _context.Reviews.AnyAsync(r => r.AppointmentId == id);
            if (alreadyReviewed)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AlreadyReviewed;
                return RedirectToAction("MyAppointments", "Booking");
            }

            return View(model);
        }

        // Saves the review and refreshes the average rating of the doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewFormViewModel model)
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var appointment = await _context.Appointments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == model.AppointmentId && a.PatientId == patientId && a.Status == AppointmentStatus.Completed);

            if (appointment == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return await ReloadFormAsync(model);
            }

            var alreadyReviewed = await _context.Reviews.AnyAsync(r => r.AppointmentId == appointment.Id);
            if (alreadyReviewed)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AlreadyReviewed;
                return RedirectToAction("MyAppointments", "Booking");
            }

            _context.Reviews.Add(new Review
            {
                AppointmentId = appointment.Id,
                DoctorId = appointment.DoctorId,
                PatientId = patientId!,
                Rating = model.Rating,
                Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The unique index on AppointmentId rejected a second review
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AlreadyReviewed;
                return RedirectToAction("MyAppointments", "Booking");
            }

            var stats = await _context.Reviews
                .Where(r => r.DoctorId == appointment.DoctorId)
                .GroupBy(r => r.DoctorId)
                .Select(g => new { Count = g.Count(), Average = g.Average(r => r.Rating) })
                .FirstAsync();

            var doctor = await _context.Doctors.Include(d => d.User).FirstAsync(d => d.Id == appointment.DoctorId);
            // Remember whether the rating was already low before this review
            var wasLowBefore = doctor.ReviewsCount >= 5 && doctor.AverageRating < 3.0;
            doctor.ReviewsCount = stats.Count;
            doctor.AverageRating = Math.Round(stats.Average, 1);
            await _context.SaveChangesAsync();
            // Notify the admins and the staff who can view reviews when the rating is low
            if (!wasLowBefore && doctor.ReviewsCount >= 5 && doctor.AverageRating < 3.0)
            {
                var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
                var viewers = await _userManager.GetUsersForClaimAsync(
                    new Claim(Permissions.ClaimType, Permissions.ViewReviews));

                var recipientIds = admins.Select(u => u.Id)
                    .Union(viewers.Select(u => u.Id))
                    .ToList();

                var doctorName = doctor.User?.FullName ?? "A doctor";
                var lowMessage = doctorName + " has an average rating of " + doctor.AverageRating.ToString("0.0") + " from " + doctor.ReviewsCount + " reviews.";

                foreach (var recipientId in recipientIds)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = recipientId,
                        Type = NotificationType.LowDoctorRating,
                        Title = "Low doctor rating",
                        Message = lowMessage,
                        Link = "/DoctorReviews/Details/" + doctor.Id,
                        TemplateKey = "Notif_LowRating",
                        Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(doctorName, doctor.AverageRating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), doctor.ReviewsCount.ToString()),
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();

                foreach (var recipientId in recipientIds)
                {
                    await _hub.Clients.User(recipientId).SendAsync("ReceiveNotification", new
                    {
                        title = "Low doctor rating",
                        message = lowMessage,
                        link = "/DoctorReviews/Details/" + doctor.Id
                    });
                }
            }
            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.ReviewThankYou;
            return RedirectToAction("MyAppointments", "Booking");
        }

        // Rebuilds the display fields of the form after a failed validation
        private async Task<IActionResult> ReloadFormAsync(ReviewFormViewModel model)
        {
            var info = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == model.AppointmentId)
                .Select(a => new
                {
                    DoctorName = a.Doctor!.User!.FullName,
                    SpecialtyName = a.Doctor.Specialty!.Name,
                    SpecialtyNameAr = a.Doctor.Specialty.NameAr,
                    a.AppointmentDate
                })
                .FirstAsync();

            model.DoctorName = info.DoctorName;
            model.SpecialtyName = info.SpecialtyName;
            model.SpecialtyNameAr = info.SpecialtyNameAr;
            model.AppointmentDate = info.AppointmentDate;

            return View(model);
        }
    }
}
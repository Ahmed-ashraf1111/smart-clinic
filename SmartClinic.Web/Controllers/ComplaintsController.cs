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
    public class ComplaintsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> _userManager;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> _hub;

        public ComplaintsController(ApplicationDbContext context, Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager, Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> hub)
        {
            _context = context;

            _userManager = userManager;
            _hub = hub;
        }

        // Shows the complaint form for a completed appointment of the logged in patient
        [HttpGet]
        public async Task<IActionResult> Create(int id)
        {
            var patientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var model = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == id && a.PatientId == patientId && a.Status == AppointmentStatus.Completed)
                .Select(a => new ComplaintFormViewModel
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

            var alreadyComplained = await _context.Complaints.AnyAsync(c => c.AppointmentId == id);
            if (alreadyComplained)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AlreadyComplained;
                return RedirectToAction("MyAppointments", "Booking");
            }

            return View(model);
        }

        // Saves the complaint with the status Open
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ComplaintFormViewModel model)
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

            var alreadyComplained = await _context.Complaints.AnyAsync(c => c.AppointmentId == appointment.Id);
            if (alreadyComplained)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AlreadyComplained;
                return RedirectToAction("MyAppointments", "Booking");
            }

            var complaintEntry = _context.Complaints.Add(new Complaint
            {
                PatientId = patientId!,
                DoctorId = appointment.DoctorId,
                AppointmentId = appointment.Id,
                Subject = model.Subject.Trim(),
                Description = model.Description.Trim(),
                Status = ComplaintStatus.Open,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var patient = await _userManager.FindByIdAsync(patientId!);
            var patientName = patient?.FullName ?? "A patient";

            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            var responders = await _userManager.GetUsersForClaimAsync(new Claim(Permissions.ClaimType, Permissions.RespondToComplaints));
            var recipientIds = admins.Select(u => u.Id).Union(responders.Select(u => u.Id)).ToList();

            var notificationTitle = "New complaint";
            var notificationMessage = patientName + " sent a complaint: " + model.Subject.Trim();
            if (notificationMessage.Length > 300)
            {
                notificationMessage = notificationMessage.Substring(0, 300);
            }
            var notificationLink = "/StaffComplaints/Details/" + complaintEntry.Entity.Id;

            foreach (var recipientId in recipientIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.NewComplaint,
                    Title = notificationTitle,
                    Message = notificationMessage,
                    Link = notificationLink,
                    TemplateKey = "Notif_NewComplaint",
                    Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(patientName.Length > 150 ? patientName.Substring(0, 150) : patientName, model.Subject.Trim().Length > 150 ? model.Subject.Trim().Substring(0, 150) : model.Subject.Trim()),
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            foreach (var recipientId in recipientIds)
            {
                await _hub.Clients.User(recipientId).SendAsync("ReceiveNotification", new { title = notificationTitle, message = notificationMessage, link = notificationLink });
            }

            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.ComplaintSent;
            return RedirectToAction("MyAppointments", "Booking");
        }

        // Rebuilds the display fields of the form after a failed validation
        private async Task<IActionResult> ReloadFormAsync(ComplaintFormViewModel model)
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
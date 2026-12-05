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
    // Staff and admin page to read and answer the complaints of the patients
    [Authorize(Policy = Permissions.RespondToComplaints)]
    public class StaffComplaintsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> _hub;

        public StaffComplaintsController(ApplicationDbContext context, Microsoft.AspNetCore.SignalR.IHubContext<SmartClinic.Web.Hubs.NotificationHub> hub)
        {
            _context = context;
            _hub = hub;
        }

        // Lists all complaints, newest first. The view splits them into tabs by status
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var complaints = await _context.Complaints
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new StaffComplaintItemViewModel
                {
                    Id = c.Id,
                    Subject = c.Subject,
                    PatientName = c.Patient!.FullName,
                    DoctorName = c.Doctor!.User!.FullName,
                    Status = c.Status,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return View(complaints);
        }

        // Shows one complaint with the reply form
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await LoadDetailsAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // Saves the status and the reply of the staff member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(StaffComplaintDetailsViewModel form)
        {
            var complaint = await _context.Complaints.FirstOrDefaultAsync(c => c.Id == form.Id);

            if (complaint == null)
            {
                return NotFound();
            }

            var response = form.Response?.Trim();

            // A resolved complaint must have a reply
            if (form.Status == ComplaintStatus.Resolved && string.IsNullOrEmpty(response))
            {
                ModelState.AddModelError(nameof(form.Response), SmartClinic.Web.Resources.SharedResource.ComplaintReplyRequired);
            }

            if (!ModelState.IsValid)
            {
                var model = await LoadDetailsAsync(form.Id);

                if (model == null)
                {
                    return NotFound();
                }

                // Keep what the staff member typed
                model.Status = form.Status;
                model.Response = form.Response;

                return View("Details", model);
            }

            var newResponse = string.IsNullOrEmpty(response) ? null : response;
            var complaintChanged = complaint.Status != form.Status || complaint.Response != newResponse;
            complaint.Status = form.Status;
            complaint.Response = string.IsNullOrEmpty(response) ? null : response;
            complaint.ReviewedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
            complaint.ResolvedAt = form.Status == ComplaintStatus.Resolved ? DateTime.UtcNow : null;

            await _context.SaveChangesAsync();

            if (complaintChanged)
            {
                var notificationTitle = "Complaint update";
                var notificationMessage = complaint.Status == ComplaintStatus.Resolved
                    ? "Your complaint \"" + complaint.Subject + "\" was resolved."
                    : "Your complaint \"" + complaint.Subject + "\" was updated.";
                var notificationLink = "/Booking/MyAppointments";

                _context.Notifications.Add(new Notification
                {
                    UserId = complaint.PatientId,
                    Type = NotificationType.ComplaintReplied,
                    Title = notificationTitle,
                    Message = notificationMessage,
                    Link = notificationLink,
                    TemplateKey = complaint.Status == ComplaintStatus.Resolved ? "Notif_ComplaintResolved" : "Notif_ComplaintUpdated",
                    Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(complaint.Subject.Length > 150 ? complaint.Subject.Substring(0, 150) : complaint.Subject),
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();

                await _hub.Clients.User(complaint.PatientId).SendAsync("ReceiveNotification", new { title = notificationTitle, message = notificationMessage, link = notificationLink });
            }

            TempData["ComplaintMessage"] = SmartClinic.Web.Resources.SharedResource.ComplaintUpdated;
            return RedirectToAction(nameof(Details), new { id = form.Id });
        }

        // Builds the details model of one complaint, returns null when it does not exist
        private async Task<StaffComplaintDetailsViewModel?> LoadDetailsAsync(int id)
        {
            return await _context.Complaints
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new StaffComplaintDetailsViewModel
                {
                    Id = c.Id,
                    Subject = c.Subject,
                    Description = c.Description,
                    PatientName = c.Patient!.FullName,
                    DoctorName = c.Doctor!.User!.FullName,
                    AppointmentDate = c.Appointment != null ? c.Appointment.AppointmentDate : (DateOnly?)null,
                    CreatedAt = c.CreatedAt,
                    ResolvedAt = c.ResolvedAt,
                    ReviewedByName = c.ReviewedBy != null ? c.ReviewedBy.FullName : null,
                    Status = c.Status,
                    Response = c.Response
                })
                .FirstOrDefaultAsync();
        }
    }
}
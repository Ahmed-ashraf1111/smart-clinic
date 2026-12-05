using SmartClinic.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Hubs;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;
using System.Security.Claims;

namespace SmartClinic.Web.Controllers
{
    [Authorize(Roles = AppRoles.Doctor)]
    public class DoctorAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hub;
        public DoctorAppointmentsController(ApplicationDbContext context, IHubContext<NotificationHub> hub)
        {
            _context = context;
            _hub = hub;
        }

        // Saves a notification for the patient and pushes it live
        private async Task NotifyPatientAsync(Appointment appointment, string title, string message, string templateKey)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = appointment.PatientId,
                Type = NotificationType.AppointmentStatusChanged,
                Title = title,
                Message = message,
                Link = "/Booking/MyAppointments",
                TemplateKey = templateKey,
                Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(appointment.AppointmentDate.ToString("yyyy-MM-dd"), appointment.StartTime.ToString("HH:mm")),
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            await _hub.Clients.User(appointment.PatientId).SendAsync("ReceiveNotification", new
            {
                title,
                message,
                link = "/Booking/MyAppointments"
            });
        }

        // Confirms a pending appointment of the logged in doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            if (appointment.Status != AppointmentStatus.Pending || appointment.AppointmentDate < today)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.CannotConfirmAppointment;
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Confirmed;
            await _context.SaveChangesAsync();

            await NotifyPatientAsync(appointment, "Appointment confirmed", $"Your appointment on {appointment.AppointmentDate:yyyy-MM-dd} at {appointment.StartTime:HH:mm} was confirmed.", "Notif_AppointmentConfirmed");

            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.AppointmentConfirmed;
            return RedirectToAction(nameof(Index));
        }

        // Rejects a pending appointment of the logged in doctor, which frees the slot again
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            if (appointment.Status != AppointmentStatus.Pending || appointment.AppointmentDate < today)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.CannotRejectAppointment;
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            await NotifyPatientAsync(appointment, "Appointment rejected", $"Your appointment on {appointment.AppointmentDate:yyyy-MM-dd} at {appointment.StartTime:HH:mm} was rejected.", "Notif_AppointmentRejected");

            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.AppointmentRejected;
            return RedirectToAction(nameof(Index));
        }

        // Marks a confirmed appointment of the logged in doctor as completed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            if (appointment.Status != AppointmentStatus.Confirmed || appointment.AppointmentDate > today)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.CannotCompleteAppointment;
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Completed;
            await _context.SaveChangesAsync();
            await NotifyPatientAsync(appointment, "Appointment completed", $"Your appointment on {appointment.AppointmentDate:yyyy-MM-dd} at {appointment.StartTime:HH:mm} was marked as completed.", "Notif_AppointmentCompleted");
            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.AppointmentCompleted;
            return RedirectToAction(nameof(Index));
        }

        // Returns only the appointments list as a partial, used by the live refresh
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == doctor.Id)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new DoctorAppointmentItemViewModel
                {
                    Id = a.Id,
                    PatientName = a.Patient != null ? a.Patient.FullName : string.Empty,
                    ClinicName = a.Clinic != null ? a.Clinic.Name : null,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Price = a.Price,
                    Status = a.Status,
                    PatientNotes = a.PatientNotes,
                    CanConfirm = a.AppointmentDate >= today && a.Status == AppointmentStatus.Pending,
                    CanComplete = a.AppointmentDate <= today && a.Status == AppointmentStatus.Confirmed
                })
                .ToListAsync();

            return PartialView("_AppointmentList", appointments);
        }

        // Lists the appointments of the logged in doctor, ordered by date then start time
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == doctor.Id)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new DoctorAppointmentItemViewModel
                {
                    Id = a.Id,
                    PatientName = a.Patient != null ? a.Patient.FullName : string.Empty,
                    ClinicName = a.Clinic != null ? a.Clinic.Name : null,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Price = a.Price,
                    Status = a.Status,
                    PatientNotes = a.PatientNotes,
                    CanConfirm = a.AppointmentDate >= today && a.Status == AppointmentStatus.Pending,
                    CanComplete = a.AppointmentDate <= today && a.Status == AppointmentStatus.Confirmed
                })
                .ToListAsync();

            return View(appointments);
        }
    }
}
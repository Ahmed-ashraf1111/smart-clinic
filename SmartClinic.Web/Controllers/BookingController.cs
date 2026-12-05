using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Helpers;
using SmartClinic.Web.Hubs;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    [Authorize(Roles = AppRoles.Patient)]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;

        // How many days ahead a patient can book
        private const int MaxDaysAhead = 30;
        private readonly IHubContext<NotificationHub> _hub;
        public BookingController(ApplicationDbContext context, IHubContext<NotificationHub> hub)
        {
            _context = context;
            _hub = hub;
        }

        // Returns as JSON the free slots of a doctor on one date
        [HttpGet]
        public async Task<IActionResult> Slots(int doctorId, DateOnly date)
        {
            var slots = await BuildSlots(doctorId, date);
            return Json(slots);
        }

        // Booking page of one approved doctor
        [HttpGet]
        public async Task<IActionResult> Book(int id)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == id && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive)
                .Select(d => new BookDoctorViewModel
                {
                    Id = d.Id,
                    FullName = d.User!.FullName,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    Title = d.Title.ToString(),
                    ProfileImageUrl = d.ProfileImageUrl,
                    MaxDaysAhead = MaxDaysAhead
                })
                .FirstOrDefaultAsync();

            if (doctor == null)
            {
                return NotFound();
            }

            // Only active periods count as working days
            var days = await _context.DoctorSchedules
                .AsNoTracking()
                .Where(s => s.DoctorId == id && s.IsActive)
                .Select(s => s.DayOfWeek)
                .Distinct()
                .ToListAsync();

            doctor.WorkingDays = days.Select(d => (int)d).ToList();

            return View(doctor);
        }

        // Saves a new pending appointment after checking everything again on the server
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(BookAppointmentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingCheckInput;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            var patientId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(patientId))
            {
                return Forbid();
            }

            var today = CairoTime.Today;

            if (model.Date < today || model.Date > today.AddDays(MaxDaysAhead))
            {
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingDayUnavailable;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            var doctorApproved = await _context.Doctors
                .AsNoTracking()
                .AnyAsync(d => d.Id == model.DoctorId && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive);

            if (!doctorApproved)
            {
                return NotFound();
            }

            // The period must belong to this doctor, be active and match the day of the date
            var schedule = await _context.DoctorSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == model.ScheduleId
                    && s.DoctorId == model.DoctorId
                    && s.IsActive
                    && s.DayOfWeek == model.Date.DayOfWeek);

            if (schedule == null)
            {
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingTimeUnavailable;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            // The start time must be a real slot of this period
            var step = TimeSpan.FromMinutes(schedule.SlotDurationMinutes);
            var endTime = model.StartTime.Add(step);
            var validSlot = model.StartTime >= schedule.StartTime
                && endTime > model.StartTime
                && endTime <= schedule.EndTime
                && (model.StartTime - schedule.StartTime).Ticks % step.Ticks == 0;

            var isPast = model.Date == today && model.StartTime <= CairoTime.TimeNow;

            if (!validSlot || isPast)
            {
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingTimeUnavailable;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            var alreadyBooked = await _context.Appointments
                .AnyAsync(a => a.DoctorId == model.DoctorId
                    && a.AppointmentDate == model.Date
                    && a.StartTime == model.StartTime
                    && a.Status != AppointmentStatus.Cancelled);

            if (alreadyBooked)
            {
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingTimeJustBooked;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = model.DoctorId,
                ClinicId = schedule.ClinicId,
                AppointmentDate = model.Date,
                StartTime = model.StartTime,
                EndTime = endTime,
                ConsultationType = schedule.ConsultationType,
                Price = schedule.Price,
                Status = AppointmentStatus.Pending,
                PatientNotes = string.IsNullOrWhiteSpace(model.PatientNotes) ? null : model.PatientNotes.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two patients took the same slot at the same moment
                TempData["BookingError"] = SmartClinic.Web.Resources.SharedResource.BookingTimeJustBooked;
                return RedirectToAction(nameof(Book), new { id = model.DoctorId });
            }

            // Notify the doctor about the new appointment
            var doctorUserId = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == model.DoctorId)
                .Select(d => d.UserId)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(doctorUserId))
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = doctorUserId,
                    Type = NotificationType.NewAppointment,
                    Title = "New appointment",
                    Message = $"New booking on {model.Date:yyyy-MM-dd} at {model.StartTime:HH:mm}.",
                    Link = "/DoctorAppointments",
                    TemplateKey = "Notif_NewAppointment",
                    Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(model.Date.ToString("yyyy-MM-dd"), model.StartTime.ToString("HH:mm")),
                    CreatedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            // Push the notification live to the doctor
            if (!string.IsNullOrEmpty(doctorUserId))
            {
                await _hub.Clients.User(doctorUserId).SendAsync("ReceiveNotification", new
                {
                    title = "New appointment",
                    message = $"New booking on {model.Date:yyyy-MM-dd} at {model.StartTime:HH:mm}.",
                    link = "/DoctorAppointments"
                });
            }
            // Tell the patients viewing this doctor that the slots changed
            await _hub.Clients.Group("doctor-" + model.DoctorId).SendAsync("SlotsChanged", model.DoctorId);
            return RedirectToAction("Confirmation", new { id = appointment.Id });
        }

        // Confirmation page of one appointment, visible only to the patient who booked it
        [HttpGet]
        public async Task<IActionResult> Confirmation(int id)
        {
            var patientId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(patientId))
            {
                return Forbid();
            }

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == id && a.PatientId == patientId)
                .Select(a => new BookingConfirmationViewModel
                {
                    Id = a.Id,
                    DoctorName = a.Doctor!.User!.FullName,
                    SpecialtyName = a.Doctor.Specialty!.Name,
                    SpecialtyNameAr = a.Doctor.Specialty.NameAr,
                    ClinicName = a.Clinic != null ? a.Clinic.Name : null,
                    ClinicAddress = a.Clinic != null ? a.Clinic.Address : null,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Price = a.Price,
                    Status = a.Status,
                    PatientNotes = a.PatientNotes
                })
                .FirstOrDefaultAsync();

            if (appointment == null)
            {
                return NotFound();
            }

            return View(appointment);
        }

        // The patient's own appointments, split into upcoming and past in the view
        [HttpGet]
        public async Task<IActionResult> MyAppointments()
        {
            var patientId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(patientId))
            {
                return Forbid();
            }

            var today = CairoTime.Today;

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.PatientId == patientId)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new AppointmentItemViewModel
                {
                    Id = a.Id,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor!.User!.FullName,
                    SpecialtyName = a.Doctor.Specialty!.Name,
                    SpecialtyNameAr = a.Doctor.Specialty.NameAr,
                    ClinicName = a.Clinic != null ? a.Clinic.Name : null,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Price = a.Price,
                    Status = a.Status,
                    CanCancel = a.AppointmentDate >= today
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed),
                    CanReview = a.Status == AppointmentStatus.Completed
    && !_context.Reviews.Any(r => r.AppointmentId == a.Id),
                    CanComplain = a.Status == AppointmentStatus.Completed
                        && !_context.Complaints.Any(c => c.AppointmentId == a.Id),
                    ComplaintState = _context.Complaints.Where(c => c.AppointmentId == a.Id).Select(c => (ComplaintStatus?)c.Status).FirstOrDefault(),
                    ComplaintResponse = _context.Complaints.Where(c => c.AppointmentId == a.Id).Select(c => c.Response).FirstOrDefault()
                })
                .ToListAsync();

            return View(appointments);
        }

        // Returns only the tabs and cards as a partial, used by the live refresh
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var patientId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(patientId))
            {
                return Forbid();
            }

            var today = CairoTime.Today;

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.PatientId == patientId)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Select(a => new AppointmentItemViewModel
                {
                    Id = a.Id,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor!.User!.FullName,
                    SpecialtyName = a.Doctor.Specialty!.Name,
                    SpecialtyNameAr = a.Doctor.Specialty.NameAr,
                    ClinicName = a.Clinic != null ? a.Clinic.Name : null,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Price = a.Price,
                    Status = a.Status,
                    CanCancel = a.AppointmentDate >= today
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed),
                    CanReview = a.Status == AppointmentStatus.Completed
    && !_context.Reviews.Any(r => r.AppointmentId == a.Id),
                    CanComplain = a.Status == AppointmentStatus.Completed
                        && !_context.Complaints.Any(c => c.AppointmentId == a.Id),
                    ComplaintState = _context.Complaints.Where(c => c.AppointmentId == a.Id).Select(c => (ComplaintStatus?)c.Status).FirstOrDefault(),
                    ComplaintResponse = _context.Complaints.Where(c => c.AppointmentId == a.Id).Select(c => c.Response).FirstOrDefault()
                })
                .ToListAsync();

            return PartialView("_AppointmentTabs", appointments);
        }

        // Cancels an upcoming appointment of the logged in patient, which frees the slot again
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var patientId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(patientId))
            {
                return Forbid();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patientId);

            if (appointment == null)
            {
                return NotFound();
            }

            var today = CairoTime.Today;
            var canCancel = appointment.AppointmentDate >= today
                && (appointment.Status == AppointmentStatus.Pending || appointment.Status == AppointmentStatus.Confirmed);

            if (!canCancel)
            {
                TempData["AppointmentError"] = SmartClinic.Web.Resources.SharedResource.AppointmentCannotCancel;
                return RedirectToAction(nameof(MyAppointments));
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            // Tell the patients viewing this doctor that the slot is free again
            await _hub.Clients.Group("doctor-" + appointment.DoctorId).SendAsync("SlotsChanged", appointment.DoctorId);
            // Notify the doctor that the patient cancelled
            var doctorUserId = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == appointment.DoctorId)
                .Select(d => d.UserId)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(doctorUserId))
            {
                var cancelMessage = $"Booking on {appointment.AppointmentDate:yyyy-MM-dd} at {appointment.StartTime:HH:mm} was cancelled by the patient.";

                _context.Notifications.Add(new Notification
                {
                    UserId = doctorUserId,
                    Type = NotificationType.AppointmentStatusChanged,
                    Title = "Appointment cancelled",
                    Message = cancelMessage,
                    Link = "/DoctorAppointments",
                    TemplateKey = "Notif_AppointmentCancelled",
                    Parameters = SmartClinic.Web.Helpers.NotificationTextHelper.JoinParameters(appointment.AppointmentDate.ToString("yyyy-MM-dd"), appointment.StartTime.ToString("HH:mm")),
                    CreatedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();

                await _hub.Clients.User(doctorUserId).SendAsync("ReceiveNotification", new
                {
                    title = "Appointment cancelled",
                    message = cancelMessage,
                    link = "/DoctorAppointments"
                });
            }

            TempData["AppointmentMessage"] = SmartClinic.Web.Resources.SharedResource.AppointmentCancelled;
            return RedirectToAction(nameof(MyAppointments));
        }

        // Builds the free slots of an approved doctor on one date
        private async Task<List<BookingSlotViewModel>> BuildSlots(int doctorId, DateOnly date)
        {
            var result = new List<BookingSlotViewModel>();

            var today = CairoTime.Today;

            // Past dates and dates too far ahead have no slots
            if (date < today || date > today.AddDays(MaxDaysAhead))
            {
                return result;
            }

            var doctorApproved = await _context.Doctors
                .AsNoTracking()
                .AnyAsync(d => d.Id == doctorId && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive);

            if (!doctorApproved)
            {
                return result;
            }

            var schedules = await _context.DoctorSchedules
                .AsNoTracking()
                .Include(s => s.Clinic)
                .Where(s => s.DoctorId == doctorId && s.IsActive && s.DayOfWeek == date.DayOfWeek)
                .ToListAsync();

            // Start times that already have a booking which is not cancelled
            var booked = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == doctorId
                    && a.AppointmentDate == date
                    && a.Status != AppointmentStatus.Cancelled)
                .Select(a => a.StartTime)
                .ToListAsync();

            var nowTime = CairoTime.TimeNow;

            return SlotGenerator.Generate(schedules, booked, date, today, nowTime);
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    // Staff and admin page to follow the appointments of each doctor
    [Authorize(Policy = Permissions.ManageAppointments)]
    public class StaffAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StaffAppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Lists the approved doctors with the number of their appointments, pending first
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .Select(d => new StaffDoctorAppointmentsViewModel
                {
                    DoctorId = d.Id,
                    DoctorName = d.User!.FullName,
                    ProfileImageUrl = d.ProfileImageUrl,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    PendingCount = d.Appointments.Count(a => a.Status == AppointmentStatus.Pending),
                    TotalCount = d.Appointments.Count()
                })
                .OrderByDescending(d => d.PendingCount)
                .ThenBy(d => d.DoctorName)
                .ToListAsync();

            return View(doctors);
        }

        // Shows the appointments of one doctor, newest first
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == id && d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .Select(d => new StaffDoctorAppointmentsDetailsViewModel
                {
                    DoctorId = d.Id,
                    DoctorName = d.User!.FullName,
                    ProfileImageUrl = d.ProfileImageUrl,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr
                })
                .FirstOrDefaultAsync();

            if (doctor == null)
            {
                return NotFound();
            }

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == id)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.StartTime)
                .Select(a => new StaffAppointmentItemViewModel
                {
                    Id = a.Id,
                    PatientFirstName = a.Patient!.FullName,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    ConsultationType = a.ConsultationType,
                    Status = a.Status
                })
                .ToListAsync();

            foreach (var appointment in appointments)
            {
                // Keep only the first word of the full name
                appointment.PatientFirstName = appointment.PatientFirstName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            }

            doctor.Appointments = appointments;

            return View(doctor);
        }
    }
}
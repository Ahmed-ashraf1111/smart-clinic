using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    // Public list of approved doctors, filtered by specialty
    public class DoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DoctorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? specialtyId)
        {
            // Only approved doctors are visible to patients
            var query = _context.Doctors
                .AsNoTracking()
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive);

            if (specialtyId.HasValue)
            {
                query = query.Where(d => d.SpecialtyId == specialtyId.Value);
            }

            var doctors = await query
                .OrderByDescending(d => d.AverageRating)
                .Select(d => new DoctorCardViewModel
                {
                    Id = d.Id,
                    FullName = d.User!.FullName,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    Title = d.Title.ToString(),
                    YearsOfExperience = d.YearsOfExperience,
                    ProfileImageUrl = d.ProfileImageUrl,
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount
                })
                .ToListAsync();

            // The selected specialty is shown in the page title
            if (specialtyId.HasValue)
            {
                var specialty = await _context.Specialties
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == specialtyId.Value);
                ViewBag.SpecialtyName = specialty?.Name;
                ViewBag.SpecialtyNameAr = specialty?.NameAr;
            }

            return View(doctors);
        }

        // Public page of one approved doctor with his clinics and active working periods
        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == id && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User!.IsActive)
                .Select(d => new DoctorDetailsViewModel
                {
                    Id = d.Id,
                    FullName = d.User!.FullName,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    Title = d.Title.ToString(),
                    YearsOfExperience = d.YearsOfExperience,
                    Bio = d.Bio,
                    ProfileImageUrl = d.ProfileImageUrl,
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount
                })
                .FirstOrDefaultAsync();

            if (doctor == null)
            {
                return NotFound();
            }

            doctor.Clinics = await _context.Clinics
                .AsNoTracking()
                .Where(c => c.Doctors.Any(d => d.Id == id))
                .OrderBy(c => c.Name)
                .Select(c => new DoctorClinicViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Address = c.Address,
                    City = c.City,
                    Phone = c.Phone,
                    DoctorsCount = c.Doctors.Count
                })
                .ToListAsync();

            // Inactive periods are hidden from patients
            doctor.Schedules = await _context.DoctorSchedules
                .AsNoTracking()
                .Where(s => s.DoctorId == id && s.IsActive)
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .Select(s => new ScheduleItemViewModel
                {
                    Id = s.Id,
                    DayOfWeek = s.DayOfWeek,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    SlotDurationMinutes = s.SlotDurationMinutes,
                    ConsultationType = s.ConsultationType,
                    ClinicName = s.Clinic != null ? s.Clinic.Name : null,
                    Price = s.Price,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            return View(doctor);
        }
    }
}
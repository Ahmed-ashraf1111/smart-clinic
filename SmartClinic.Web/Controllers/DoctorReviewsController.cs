using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    // Staff and admin page to follow the rating of each doctor
    [Authorize(Policy = Permissions.ViewReviews)]
    public class DoctorReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DoctorReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Lists the approved doctors with their average rating, doctors without reviews go last
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .OrderBy(d => d.ReviewsCount == 0)
                .ThenBy(d => d.AverageRating)
                .Select(d => new DoctorReviewSummaryViewModel
                {
                    DoctorId = d.Id,
                    DoctorName = d.User!.FullName,
                    ProfileImageUrl = d.ProfileImageUrl,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount
                })
                .ToListAsync();

            return View(doctors);
        }

        // Shows the reviews of one doctor, newest first
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _context.Doctors
                .AsNoTracking()
                .Where(d => d.Id == id && d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .Select(d => new DoctorReviewDetailsViewModel
                {
                    DoctorId = d.Id,
                    DoctorName = d.User!.FullName,
                    ProfileImageUrl = d.ProfileImageUrl,
                    SpecialtyName = d.Specialty!.Name,
                    SpecialtyNameAr = d.Specialty.NameAr,
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount
                })
                .FirstOrDefaultAsync();

            if (doctor == null)
            {
                return NotFound();
            }

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.DoctorId == id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new DoctorReviewItemViewModel
                {
                    Rating = r.Rating,
                    Comment = r.Comment,
                    PatientFirstName = r.Patient!.FullName,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            foreach (var review in reviews)
            {
                // Keep only the first word of the full name
                review.PatientFirstName = review.PatientFirstName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            }

            doctor.Reviews = reviews;

            return View(doctor);
        }
    }
}
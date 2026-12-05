using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Controllers
{
    [Authorize(Policy = Permissions.ViewReports)]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Shows totals and a per doctor table
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ReportsViewModel
            {
                ApprovedDoctors = await _context.Doctors.CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Approved),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ConfirmedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed),
                CancelledAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Cancelled),
                TotalComplaints = await _context.Complaints.CountAsync()
            };

            model.Doctors = await _context.Doctors
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .OrderBy(d => d.Id)
                .Select(d => new DoctorReportItemViewModel
                {
                    DoctorId = d.Id,
                    DoctorName = d.User!.FullName,
                    TotalAppointments = _context.Appointments.Count(a => a.DoctorId == d.Id && a.Status != AppointmentStatus.Cancelled),
                    CompletedAppointments = _context.Appointments.Count(a => a.DoctorId == d.Id && a.Status == AppointmentStatus.Completed),
                    AverageRating = d.AverageRating,
                    ReviewsCount = d.ReviewsCount
                })
                .ToListAsync();

            return View(model);
        }
    }
}
using SmartClinic.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;
using System.Security.Claims;

namespace SmartClinic.Web.Controllers
{
    [Authorize(Roles = AppRoles.Doctor)]
    public class DoctorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        // Max size of the profile image in bytes (2 MB)
        private const long MaxImageSize = 2 * 1024 * 1024;

        public DoctorController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Shows the approval status to doctors who are not approved yet
        [HttpGet]
        public async Task<IActionResult> Status()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .Include(d => d.Specialty)
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            // Approved doctors do not need this page
            if (doctor.ApprovalStatus == DoctorApprovalStatus.Approved)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(doctor);
        }

        // Shows the numbers of the logged in doctor
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            // Doctors who are not approved yet only see the status page
            if (doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                return RedirectToAction(nameof(Status));
            }

            var today = CairoTime.Today;

            var model = new DoctorDashboardViewModel
            {
                TodayAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.AppointmentDate == today && a.Status != AppointmentStatus.Cancelled),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Pending),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Completed),
                AverageRating = doctor.AverageRating,
                ReviewsCount = doctor.ReviewsCount
            };

            // Appointments per day for the last 7 days, today included
            var firstDay = today.AddDays(-6);

            var dayCounts = await _context.Appointments
                .Where(a => a.DoctorId == doctor.Id && a.AppointmentDate >= firstDay && a.AppointmentDate <= today && a.Status != AppointmentStatus.Cancelled)
                .GroupBy(a => a.AppointmentDate)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync();

            for (var i = 0; i < 7; i++)
            {
                var day = firstDay.AddDays(i);
                model.ChartLabels.Add(day.ToString("ddd dd/MM"));
                model.ChartValues.Add(dayCounts.FirstOrDefault(c => c.Day == day)?.Count ?? 0);
            }

            return View(model);
        }

        // Returns only the stat cards, used by the live refresh on the dashboard
        [HttpGet]
        public async Task<IActionResult> Stats()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null || doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                return NotFound();
            }

            var today = CairoTime.Today;

            var model = new DoctorDashboardViewModel
            {
                TodayAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.AppointmentDate == today && a.Status != AppointmentStatus.Cancelled),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Pending),
                CompletedAppointments = await _context.Appointments.CountAsync(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Completed),
                AverageRating = doctor.AverageRating,
                ReviewsCount = doctor.ReviewsCount
            };

            // Same last 7 days data as the Dashboard action, so the chart can refresh live
            var firstDay = today.AddDays(-6);

            var dayCounts = await _context.Appointments
                .Where(a => a.DoctorId == doctor.Id && a.AppointmentDate >= firstDay && a.AppointmentDate <= today && a.Status != AppointmentStatus.Cancelled)
                .GroupBy(a => a.AppointmentDate)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync();

            for (var i = 0; i < 7; i++)
            {
                var day = firstDay.AddDays(i);
                model.ChartLabels.Add(day.ToString("ddd dd/MM"));
                model.ChartValues.Add(dayCounts.FirstOrDefault(c => c.Day == day)?.Count ?? 0);
            }

            return PartialView("_DashboardStats", model);
        }

        // Shows the profile page of the logged in doctor
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var model = new DoctorProfileViewModel
            {
                FullName = doctor.User?.FullName ?? string.Empty,
                SpecialtyName = (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" && !string.IsNullOrEmpty(doctor.Specialty?.NameAr))
                    ? doctor.Specialty!.NameAr!
                    : doctor.Specialty?.Name ?? string.Empty,
                Bio = doctor.Bio,
                YearsOfExperience = doctor.YearsOfExperience,
                ProfileImageUrl = doctor.ProfileImageUrl,
            };

            return View(model);
        }

        // Saves a new profile image for the logged in doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(DoctorProfileViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var file = model.ImageFile;

            if (file == null || file.Length == 0)
            {
                TempData["ProfileError"] = SmartClinic.Web.Resources.SharedResource.ProfileChooseImageFirst;
                return RedirectToAction(nameof(Profile));
            }

            if (file.Length > MaxImageSize)
            {
                TempData["ProfileError"] = SmartClinic.Web.Resources.SharedResource.ProfileImageTooLarge;
                return RedirectToAction(nameof(Profile));
            }

            // Check the extension and the first bytes of the file, not only the content type
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowed.Contains(extension) || !await HasImageSignature(file, extension))
            {
                TempData["ProfileError"] = SmartClinic.Web.Resources.SharedResource.ProfileImageTypeNotAllowed;
                return RedirectToAction(nameof(Profile));
            }

            var folder = Path.Combine(_environment.WebRootPath, "uploads", "doctors");
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + extension;
            var fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Delete the old image if there is one
            if (!string.IsNullOrEmpty(doctor.ProfileImageUrl))
            {
                var oldName = Path.GetFileName(doctor.ProfileImageUrl);
                var oldPath = Path.Combine(folder, oldName);

                if (System.IO.File.Exists(oldPath))
                {
                    System.IO.File.Delete(oldPath);
                }
            }

            doctor.ProfileImageUrl = "/uploads/doctors/" + fileName;
            await _context.SaveChangesAsync();

            TempData["ProfileMessage"] = SmartClinic.Web.Resources.SharedResource.ProfileImageUpdated;
            return RedirectToAction(nameof(Profile));
        }

        // Saves the bio and the years of experience of the logged in doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfileInfo(EditProfileInfoViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault();

                TempData["ProfileError"] = firstError ?? SmartClinic.Web.Resources.SharedResource.ProfileCheckData;
                return RedirectToAction(nameof(Profile));
            }

            var bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();

            doctor.Bio = bio;
            doctor.YearsOfExperience = model.YearsOfExperience!.Value;

            await _context.SaveChangesAsync();

            TempData["ProfileMessage"] = SmartClinic.Web.Resources.SharedResource.ProfileInfoUpdated;
            return RedirectToAction(nameof(Profile));
        }

        // Lists the clinics of the logged in doctor with the number of doctors in each one
        [HttpGet]
        public async Task<IActionResult> Clinics()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinics = await _context.Clinics
                .AsNoTracking()
                .Where(c => c.Doctors.Any(d => d.Id == doctor.Id))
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

            return View(clinics);
        }

        // Returns as JSON the clinics of a city that the logged in doctor has not joined yet
        [HttpGet]
        public async Task<IActionResult> CityClinics(string? city)
        {
            var cleanCity = (city ?? string.Empty).Trim();

            if (cleanCity.Length == 0)
            {
                return Json(new List<DoctorClinicViewModel>());
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinics = await _context.Clinics
                .AsNoTracking()
                .Where(c => c.City == cleanCity && !c.Doctors.Any(d => d.Id == doctor.Id))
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

            return Json(clinics);
        }

        // Shows the form to add a new clinic
        [HttpGet]
        public async Task<IActionResult> AddClinic()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctorExists = await _context.Doctors
                .AnyAsync(d => d.UserId == userId);

            if (!doctorExists)
            {
                return NotFound();
            }

            return View(new AddClinicViewModel());
        }

        // Creates a new clinic and links the doctor to it
        // If the same clinic already exists, the doctor joins it instead of creating a duplicate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClinic(AddClinicViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var name = model.Name.Trim();
            var address = model.Address.Trim();
            var city = model.City.Trim();
            var phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();

            // Look for the same clinic, ignoring the case of the letters
            var lowerName = name.ToLower();
            var lowerAddress = address.ToLower();
            var lowerCity = city.ToLower();

            var existing = await _context.Clinics
                .Include(c => c.Doctors)
                .FirstOrDefaultAsync(c => c.Name.ToLower() == lowerName
                    && c.Address.ToLower() == lowerAddress
                    && c.City.ToLower() == lowerCity);

            if (existing != null)
            {
                if (existing.Doctors.Any(d => d.Id == doctor.Id))
                {
                    TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.AlreadyInClinic;
                    return RedirectToAction(nameof(Clinics));
                }

                existing.Doctors.Add(doctor);
                await _context.SaveChangesAsync();

                TempData["ClinicMessage"] = SmartClinic.Web.Resources.SharedResource.ClinicExistedAdded;
                return RedirectToAction(nameof(Clinics));
            }

            var clinic = new Clinic
            {
                Name = name,
                Address = address,
                City = city,
                Phone = phone
            };

            clinic.Doctors.Add(doctor);

            _context.Clinics.Add(clinic);
            await _context.SaveChangesAsync();

            TempData["ClinicMessage"] = SmartClinic.Web.Resources.SharedResource.ClinicAdded;
            return RedirectToAction(nameof(Clinics));
        }

        // Links the logged in doctor to an existing clinic picked from the city list
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinClinic(int clinicId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics
                .Include(c => c.Doctors)
                .FirstOrDefaultAsync(c => c.Id == clinicId);

            if (clinic == null)
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicNotFound;
                return RedirectToAction(nameof(Clinics));
            }

            if (clinic.Doctors.Any(d => d.Id == doctor.Id))
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.AlreadyInClinic;
                return RedirectToAction(nameof(Clinics));
            }

            clinic.Doctors.Add(doctor);
            await _context.SaveChangesAsync();

            TempData["ClinicMessage"] = SmartClinic.Web.Resources.SharedResource.AddedToClinic;
            return RedirectToAction(nameof(Clinics));
        }

        // Removes the logged in doctor from a clinic, unless he still has schedules in it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveClinic(int clinicId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics
                .Include(c => c.Doctors)
                .FirstOrDefaultAsync(c => c.Id == clinicId);

            if (clinic == null || !clinic.Doctors.Any(d => d.Id == doctor.Id))
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicNotFound;
                return RedirectToAction(nameof(Clinics));
            }

            // A doctor cannot leave a clinic while he still has schedules in it
            var hasSchedules = await _context.DoctorSchedules
                .AnyAsync(s => s.DoctorId == doctor.Id && s.ClinicId == clinicId);

            if (hasSchedules)
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.DeleteSchedulesFirst;
                return RedirectToAction(nameof(Clinics));
            }

            var member = clinic.Doctors.First(d => d.Id == doctor.Id);
            clinic.Doctors.Remove(member);
            await _context.SaveChangesAsync();

            TempData["ClinicMessage"] = SmartClinic.Web.Resources.SharedResource.LeftClinic;
            return RedirectToAction(nameof(Clinics));
        }

        // Shows the edit form of a clinic, only when the logged in doctor is the only doctor in it
        [HttpGet]
        public async Task<IActionResult> EditClinic(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics
                .AsNoTracking()
                .Include(c => c.Doctors)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clinic == null || !clinic.Doctors.Any(d => d.Id == doctor.Id))
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicNotFound;
                return RedirectToAction(nameof(Clinics));
            }

            if (clinic.Doctors.Count > 1)
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicSharedCannotEdit;
                return RedirectToAction(nameof(Clinics));
            }

            var model = new AddClinicViewModel
            {
                Name = clinic.Name,
                Address = clinic.Address,
                City = clinic.City,
                Phone = clinic.Phone
            };

            ViewData["ClinicId"] = clinic.Id;
            return View(model);
        }

        // Saves the new data of a clinic, only when the logged in doctor is the only doctor in it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditClinic(int id, AddClinicViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics
                .Include(c => c.Doctors)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clinic == null || !clinic.Doctors.Any(d => d.Id == doctor.Id))
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicNotFound;
                return RedirectToAction(nameof(Clinics));
            }

            // The check is repeated here because another doctor may have joined after the form was opened
            if (clinic.Doctors.Count > 1)
            {
                TempData["ClinicError"] = SmartClinic.Web.Resources.SharedResource.ClinicSharedCannotEdit;
                return RedirectToAction(nameof(Clinics));
            }

            ViewData["ClinicId"] = clinic.Id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var name = model.Name.Trim();
            var address = model.Address.Trim();
            var city = model.City.Trim();
            var phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();

            // Do not allow the same name, address and city as another clinic
            var lowerName = name.ToLower();
            var lowerAddress = address.ToLower();
            var lowerCity = city.ToLower();

            var duplicate = await _context.Clinics
                .AnyAsync(c => c.Id != id
                    && c.Name.ToLower() == lowerName
                    && c.Address.ToLower() == lowerAddress
                    && c.City.ToLower() == lowerCity);

            if (duplicate)
            {
                ModelState.AddModelError(string.Empty, SmartClinic.Web.Resources.SharedResource.ClinicDuplicate);
                return View(model);
            }

            clinic.Name = name;
            clinic.Address = address;
            clinic.City = city;
            clinic.Phone = phone;

            await _context.SaveChangesAsync();

            TempData["ClinicMessage"] = SmartClinic.Web.Resources.SharedResource.ClinicUpdated;
            return RedirectToAction(nameof(Clinics));
        }

        // Lists the working periods of the logged in doctor, ordered by day and start time
        [HttpGet]
        public async Task<IActionResult> Schedules()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var schedules = await _context.DoctorSchedules
                .AsNoTracking()
                .Where(s => s.DoctorId == doctor.Id)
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

            return View(schedules);
        }

        // Shows the form to add working periods
        [HttpGet]
        public async Task<IActionResult> AddSchedule()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var model = new AddScheduleViewModel();
            model.Clinics = await LoadDoctorClinics(doctor.Id);

            return View(model);
        }

        // Creates one schedule row for each selected day
        // If any selected day overlaps an existing period, nothing is added
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSchedule(AddScheduleViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            model.Clinics = await LoadDoctorClinics(doctor.Id);

            // Online periods have no clinic, in clinic periods must use a clinic of this doctor
            if (model.ConsultationType == ConsultationType.Online)
            {
                model.ClinicId = null;
                ModelState.Remove(nameof(model.ClinicId));
            }
            else if (model.ClinicId != null && !model.Clinics.Any(c => c.Id == model.ClinicId))
            {
                ModelState.AddModelError(nameof(model.ClinicId), SmartClinic.Web.Resources.SharedResource.ChooseOneOfYourClinics);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var days = model.Days.Distinct().ToList();

            var existing = await _context.DoctorSchedules
                .AsNoTracking()
                .Where(s => s.DoctorId == doctor.Id && days.Contains(s.DayOfWeek))
                .ToListAsync();

            // Two periods overlap when each one starts before the other ends
            var overlapDays = existing
                .Where(s => model.StartTime < s.EndTime && s.StartTime < model.EndTime)
                .Select(s => s.DayOfWeek)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (overlapDays.Count > 0)
            {
                ModelState.AddModelError(string.Empty,
                    SmartClinic.Web.Resources.SharedResource.ScheduleDaysOverlap + " " + string.Join(", ", overlapDays.Select(d => System.Globalization.CultureInfo.CurrentUICulture.DateTimeFormat.GetDayName(d))));
                return View(model);
            }

            var onlineLink = model.ConsultationType == ConsultationType.Online
                ? model.OnlineMeetingUrl?.Trim()
                : null;

            foreach (var day in days)
            {
                _context.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctor.Id,
                    ClinicId = model.ClinicId,
                    DayOfWeek = day,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    SlotDurationMinutes = model.SlotDurationMinutes,
                    ConsultationType = model.ConsultationType,
                    Price = model.Price,
                    OnlineMeetingUrl = onlineLink,
                    IsActive = true
                });
            }

            await _context.SaveChangesAsync();

            TempData["ScheduleMessage"] = SmartClinic.Web.Resources.SharedResource.SchedulesAdded;
            return RedirectToAction(nameof(Schedules));
        }
        // Deletes one working period of the logged in doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.Id == id && s.DoctorId == doctor.Id);

            if (schedule == null)
            {
                TempData["ScheduleError"] = SmartClinic.Web.Resources.SharedResource.ScheduleNotFound;
                return RedirectToAction(nameof(Schedules));
            }
            // A period cannot be deleted while it still has upcoming appointments
            var today = CairoTime.Today;

            var upcoming = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == doctor.Id
                    && a.AppointmentDate >= today
                    && a.StartTime >= schedule.StartTime
                    && a.StartTime < schedule.EndTime
                    && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
                .Select(a => a.AppointmentDate)
                .ToListAsync();

            if (upcoming.Any(d => d.DayOfWeek == schedule.DayOfWeek))
            {
                TempData["ScheduleError"] = SmartClinic.Web.Resources.SharedResource.SchedulePeriodHasAppointments;
                return RedirectToAction(nameof(Schedules));
            }
            _context.DoctorSchedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["ScheduleMessage"] = SmartClinic.Web.Resources.SharedResource.SchedulePeriodDeleted;
            return RedirectToAction(nameof(Schedules));
        }

        // Turns one working period of the logged in doctor on or off
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSchedule(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.Id == id && s.DoctorId == doctor.Id);

            if (schedule == null)
            {
                TempData["ScheduleError"] = SmartClinic.Web.Resources.SharedResource.ScheduleNotFound;
                return RedirectToAction(nameof(Schedules));
            }
            // A period cannot be turned off while it still has upcoming appointments
            if (schedule.IsActive)
            {
                var today = CairoTime.Today;

                var upcoming = await _context.Appointments
                    .AsNoTracking()
                    .Where(a => a.DoctorId == doctor.Id
                        && a.AppointmentDate >= today
                        && a.StartTime >= schedule.StartTime
                        && a.StartTime < schedule.EndTime
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
                    .Select(a => a.AppointmentDate)
                    .ToListAsync();

                if (upcoming.Any(d => d.DayOfWeek == schedule.DayOfWeek))
                {
                    TempData["ScheduleError"] = SmartClinic.Web.Resources.SharedResource.SchedulePeriodHasAppointments;
                    return RedirectToAction(nameof(Schedules));
                }
            }

            schedule.IsActive = !schedule.IsActive;
            await _context.SaveChangesAsync();

            TempData["ScheduleMessage"] = schedule.IsActive
                ? SmartClinic.Web.Resources.SharedResource.SchedulePeriodActivated
                : SmartClinic.Web.Resources.SharedResource.SchedulePeriodDeactivated;
            return RedirectToAction(nameof(Schedules));
        }
        // Loads the clinics of a doctor for the clinic dropdown
        private async Task<List<DoctorClinicViewModel>> LoadDoctorClinics(int doctorId)
        {
            return await _context.Clinics
                .AsNoTracking()
                .Where(c => c.Doctors.Any(d => d.Id == doctorId))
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
        }

        // Reads the first bytes of the file and compares them with the known image signatures
        private static async Task<bool> HasImageSignature(IFormFile file, string extension)
        {
            var header = new byte[12];

            using (var stream = file.OpenReadStream())
            {
                var read = await stream.ReadAsync(header, 0, header.Length);
                if (read < 12)
                {
                    return false;
                }
            }

            if (extension == ".jpg" || extension == ".jpeg")
            {
                return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            }

            // WEBP files start with RIFF and have WEBP at byte 8
            return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
        }
    }
}
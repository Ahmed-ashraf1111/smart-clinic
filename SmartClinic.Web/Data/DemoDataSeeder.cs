using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Models;
using System.Security.Claims;

namespace SmartClinic.Web.Data
{
    // Adds fictional demo data for the live demo. Runs only when Seed:DemoData is true.
    public static class DemoDataSeeder
    {
        private const string DemoPassword = "Demo@12345";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            if (configuration["Seed:DemoData"] != "true")
            {
                return;
            }

            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Do nothing if the demo data (or any doctor) already exists
            if (await context.Doctors.AnyAsync())
            {
                // Existing database: only set the static demo photos for the demo doctors
                var demoDoctors = await context.Doctors
                    .Include(d => d.User)
                    .Where(d => d.User != null && d.User.Email != null && d.User.Email.EndsWith("@demo.smartclinic.com"))
                    .ToListAsync();

                foreach (var demoDoctor in demoDoctors)
                {
                    if (demoDoctor.ProfileImageUrl != null && demoDoctor.ProfileImageUrl.StartsWith("/images/demo-doctors/"))
                    {
                        continue;
                    }

                    var photoName = demoDoctor.User!.Email!.Split('@')[0].Replace("dr.", "");
                    demoDoctor.ProfileImageUrl = "/images/demo-doctors/" + photoName + ".jpg";
                }

                await context.SaveChangesAsync();

                // Demo appointments inside the last 7 days so the doctor dashboard chart is not empty
                var chartDoctor = demoDoctors.FirstOrDefault(d => d.User!.Email == "dr.omar@demo.smartclinic.com");
                var chartMarker = "demo-chart-data";

                if (chartDoctor != null && !await context.Appointments.AnyAsync(a => a.PatientNotes == chartMarker))
                {
                    var chartPatients = new List<ApplicationUser>();
                    foreach (var patientEmail in new[] { "patient.salma@demo.smartclinic.com", "patient.youssef@demo.smartclinic.com", "patient.hoda@demo.smartclinic.com" })
                    {
                        var chartPatient = await userManager.FindByEmailAsync(patientEmail);
                        if (chartPatient != null)
                        {
                            chartPatients.Add(chartPatient);
                        }
                    }

                    var chartClinic = await context.Clinics.FirstOrDefaultAsync(c => c.Name == "Nile Care Clinic");

                    if (chartPatients.Count == 3 && chartClinic != null)
                    {
                        var chartToday = SmartClinic.Web.Helpers.CairoTime.Today;

                        // Days back from today and start time of each demo appointment
                        var chartSlots = new[]
                        {
                            new { DaysBack = 1, Start = new TimeOnly(10, 0) },
                            new { DaysBack = 1, Start = new TimeOnly(11, 0) },
                            new { DaysBack = 2, Start = new TimeOnly(10, 0) },
                            new { DaysBack = 4, Start = new TimeOnly(10, 0) },
                            new { DaysBack = 4, Start = new TimeOnly(10, 30) }
                        };

                        for (var i = 0; i < chartSlots.Length; i++)
                        {
                            context.Appointments.Add(new Appointment
                            {
                                PatientId = chartPatients[i % chartPatients.Count].Id,
                                DoctorId = chartDoctor.Id,
                                ClinicId = chartClinic.Id,
                                AppointmentDate = chartToday.AddDays(-chartSlots[i].DaysBack),
                                StartTime = chartSlots[i].Start,
                                EndTime = chartSlots[i].Start.AddMinutes(30),
                                ConsultationType = ConsultationType.InClinic,
                                Price = 600m,
                                Status = AppointmentStatus.Completed,
                                PatientNotes = chartMarker
                            });
                        }

                        await context.SaveChangesAsync();
                    }
                }
                return;
            }

            var specialtyIds = new[] { 1, 8, 2, 3, 4, 5 };
            foreach (var id in specialtyIds)
            {
                if (!await context.Specialties.AnyAsync(s => s.Id == id))
                {
                    throw new InvalidOperationException("Demo data needs specialty " + id + " but it does not exist.");
                }
            }

            var clinics = new List<Clinic>
            {
                new Clinic { Name = "Nile Care Clinic", Address = "12 Corniche Street", City = "Cairo", Phone = "0221234501" },
                new Clinic { Name = "Delta Health Center", Address = "45 Gomhoria Street", City = "Mansoura", Phone = "0502345602" },
                new Clinic { Name = "Alexandria Medical Point", Address = "8 El Horreya Road", City = "Alexandria", Phone = "0343456703" }
            };
            context.Clinics.AddRange(clinics);
            await context.SaveChangesAsync();

            var doctorData = new[]
            {
                new { Email = "dr.mona@demo.smartclinic.com", Photo = "mona.jpg", Name = "Dr. Mona Hassan", Spec = 1, Title = DoctorTitle.Consultant, Years = 15, Clinic = 0, Price = 400m, Bio = "Demo profile. Consultant with long experience in her field." },
                new { Email = "dr.omar@demo.smartclinic.com", Photo = "omar.jpg", Name = "Dr. Omar Fathy", Spec = 8, Title = DoctorTitle.Professor, Years = 22, Clinic = 0, Price = 600m, Bio = "Demo profile. Professor and heart specialist." },
                new { Email = "dr.laila@demo.smartclinic.com", Photo = "laila.jpg", Name = "Dr. Laila Samir", Spec = 2, Title = DoctorTitle.Specialist, Years = 8, Clinic = 1, Price = 300m, Bio = "Demo profile. Friendly specialist who likes clear explanations." },
                new { Email = "dr.karim@demo.smartclinic.com", Photo = "karim.jpg", Name = "Dr. Karim Adel", Spec = 3, Title = DoctorTitle.Lecturer, Years = 11, Clinic = 1, Price = 350m, Bio = "Demo profile. University lecturer and practicing doctor." },
                new { Email = "dr.nour@demo.smartclinic.com", Photo = "nour.jpg", Name = "Dr. Nour Khaled", Spec = 4, Title = DoctorTitle.Resident, Years = 4, Clinic = 2, Price = 200m, Bio = "Demo profile. Young resident doctor." },
                new { Email = "dr.hany@demo.smartclinic.com", Photo = "hany.jpg", Name = "Dr. Hany Mostafa", Spec = 5, Title = DoctorTitle.AssistantProfessor, Years = 13, Clinic = 2, Price = 450m, Bio = "Demo profile. Assistant professor with a calm approach." }
            };

            var doctors = new List<Doctor>();
            var index = 1;
            foreach (var item in doctorData)
            {
                var user = await CreateUserAsync(userManager, item.Email, item.Name, AppRoles.Doctor);

                var doctor = new Doctor
                {
                    UserId = user.Id,
                    SpecialtyId = item.Spec,
                    Title = item.Title,
                    LicenseNumber = "DEMO-" + (1000 + index),
                    Bio = item.Bio,
                    ProfileImageUrl = "/images/demo-doctors/" + item.Photo,
                    YearsOfExperience = item.Years,
                    ApprovalStatus = DoctorApprovalStatus.Approved
                };
                doctor.Clinics.Add(clinics[item.Clinic]);
                context.Doctors.Add(doctor);
                await context.SaveChangesAsync();

                // Two working periods per doctor
                context.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctor.Id,
                    ClinicId = clinics[item.Clinic].Id,
                    DayOfWeek = DayOfWeek.Saturday,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(14, 0),
                    SlotDurationMinutes = 30,
                    ConsultationType = ConsultationType.InClinic,
                    Price = item.Price
                });
                context.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctor.Id,
                    ClinicId = clinics[item.Clinic].Id,
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeOnly(16, 0),
                    EndTime = new TimeOnly(20, 0),
                    SlotDurationMinutes = 30,
                    ConsultationType = ConsultationType.InClinic,
                    Price = item.Price
                });
                await context.SaveChangesAsync();

                doctors.Add(doctor);
                index++;
            }

            // Demo patients
            var patientData = new[]
            {
                new { Email = "patient.salma@demo.smartclinic.com", Name = "Salma Ibrahim" },
                new { Email = "patient.youssef@demo.smartclinic.com", Name = "Youssef Tarek" },
                new { Email = "patient.hoda@demo.smartclinic.com", Name = "Hoda Mahmoud" }
            };

            var patients = new List<ApplicationUser>();
            foreach (var item in patientData)
            {
                patients.Add(await CreateUserAsync(userManager, item.Email, item.Name, AppRoles.Patient));
            }

            // One demo staff account with a few permissions
            var staff = await CreateUserAsync(userManager, "staff@demo.smartclinic.com", "Demo Staff", AppRoles.Staff);
            foreach (var permission in new[] { "ManageDoctors", "ViewReviews", "ManageAppointments", "ViewReports" })
            {
                await userManager.AddClaimAsync(staff, new Claim("Permission", permission));
            }

            // Completed appointments in the past, each with a review
            var comments = new[]
            {
                "Very clear explanation and a calm attitude.",
                "On time and professional.",
                "Helpful visit, thank you.",
                "Good experience overall.",
                "Took the time to answer all my questions.",
                "Nice clinic and friendly doctor."
            };
            var ratings = new[] { 5, 4, 5, 4, 5, 3 };

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            for (var i = 0; i < doctors.Count; i++)
            {
                var doctor = doctors[i];
                var patient = patients[i % patients.Count];

                var appointment = new Appointment
                {
                    PatientId = patient.Id,
                    DoctorId = doctor.Id,
                    ClinicId = clinics[doctorData[i].Clinic].Id,
                    AppointmentDate = today.AddDays(-7 - i),
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(10, 30),
                    ConsultationType = ConsultationType.InClinic,
                    Price = doctorData[i].Price,
                    Status = AppointmentStatus.Completed
                };
                context.Appointments.Add(appointment);
                await context.SaveChangesAsync();

                context.Reviews.Add(new Review
                {
                    AppointmentId = appointment.Id,
                    DoctorId = doctor.Id,
                    PatientId = patient.Id,
                    Rating = ratings[i],
                    Comment = comments[i]
                });

                doctor.AverageRating = ratings[i];
                doctor.ReviewsCount = 1;
                await context.SaveChangesAsync();
            }

            // A few upcoming pending appointments so the doctor pages are not empty
            for (var i = 0; i < 3; i++)
            {
                context.Appointments.Add(new Appointment
                {
                    PatientId = patients[i].Id,
                    DoctorId = doctors[i].Id,
                    ClinicId = clinics[doctorData[i].Clinic].Id,
                    AppointmentDate = today.AddDays(3 + i),
                    StartTime = new TimeOnly(11, 0),
                    EndTime = new TimeOnly(11, 30),
                    ConsultationType = ConsultationType.InClinic,
                    Price = doctorData[i].Price,
                    Status = AppointmentStatus.Pending
                });
            }
            await context.SaveChangesAsync();
        }

        private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> userManager, string email, string fullName, string role)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true
            };

            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException("Could not create demo user " + email + ": " + errors);
            }

            await userManager.AddToRoleAsync(user, role);
            return user;
        }
    }
}
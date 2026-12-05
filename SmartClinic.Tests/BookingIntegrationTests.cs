using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;

namespace SmartClinic.Tests;

public class BookingIntegrationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public BookingIntegrationTests(TestWebAppFactory factory)
    {
        _factory = factory;
    }

    private static string ReadToken(string html, string action)
    {
        int formStart = html.IndexOf("action=\"" + action + "\"", StringComparison.Ordinal);
        Assert.True(formStart >= 0, "Form not found: " + action);

        Match match = Regex.Match(
            html.Substring(formStart),
            "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Anti-forgery token not found");

        return match.Groups[1].Value;
    }

    private HttpClient NewClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    private async Task RegisterAsync(HttpClient client, string path, Dictionary<string, string> fields)
    {
        string html = await client.GetStringAsync(path);
        fields["__RequestVerificationToken"] = ReadToken(html, path);

        var response = await client.PostAsync(path, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task LoginAsync(HttpClient client, string email, string password)
    {
        string html = await client.GetStringAsync("/Account/Login");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = ReadToken(html, "/Account/Login")
        });

        var response = await client.PostAsync("/Account/Login", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    // Registers a doctor through the site, then approves it and adds one working period directly in the test database.
    private async Task<(int DoctorId, int ScheduleId)> CreateApprovedDoctorAsync(DateOnly date)
    {
        string email = "doctor-" + Guid.NewGuid().ToString("N") + "@test.local";
        var client = NewClient();

        await RegisterAsync(client, "/Account/RegisterDoctor", new Dictionary<string, string>
        {
            ["FullName"] = "Integration Doctor",
            ["Email"] = email,
            ["PhoneNumber"] = "01012345678",
            ["DateOfBirth"] = "1985-03-10",
            ["Password"] = "Doctor@12345",
            ["ConfirmPassword"] = "Doctor@12345",
            ["SpecialtyId"] = "1",
            ["Title"] = "0",
            ["LicenseNumber"] = "LIC-" + Guid.NewGuid().ToString("N").Substring(0, 8),
            ["YearsOfExperience"] = "5",
            ["Bio"] = ""
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var doctor = db.Doctors.Single(d => d.User!.Email == email);
        doctor.ApprovalStatus = DoctorApprovalStatus.Approved;

        var schedule = new DoctorSchedule
        {
            DoctorId = doctor.Id,
            DayOfWeek = date.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0)
        };
        db.DoctorSchedules.Add(schedule);
        db.SaveChanges();

        return (doctor.Id, schedule.Id);
    }

    [Fact]
    public async Task Patient_Book_CreatesPendingAppointmentAndNotifiesDoctor()
    {
        var date = DateOnly.FromDateTime(DateTime.Now).AddDays(1);
        var (doctorId, scheduleId) = await CreateApprovedDoctorAsync(date);

        string patientEmail = "patient-" + Guid.NewGuid().ToString("N") + "@test.local";
        var patient = NewClient();

        await RegisterAsync(patient, "/Account/RegisterPatient", new Dictionary<string, string>
        {
            ["FullName"] = "Integration Patient",
            ["Email"] = patientEmail,
            ["PhoneNumber"] = "01012345678",
            ["DateOfBirth"] = "1999-05-20",
            ["Password"] = "Patient@12345",
            ["ConfirmPassword"] = "Patient@12345"
        });
        await LoginAsync(patient, patientEmail, "Patient@12345");

        string bookPath = "/Booking/Book/" + doctorId;
        string page = await patient.GetStringAsync(bookPath);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DoctorId"] = doctorId.ToString(),
            ["Date"] = date.ToString("yyyy-MM-dd"),
            ["ScheduleId"] = scheduleId.ToString(),
            ["StartTime"] = "10:00:00",
            ["PatientNotes"] = "Integration test booking",
            ["__RequestVerificationToken"] = ReadToken(page, bookPath)
        });

        var response = await patient.PostAsync(bookPath, form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Booking/Confirmation/", response.Headers.Location!.OriginalString);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var appointment = db.Appointments.Single(a => a.DoctorId == doctorId);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        Assert.Equal(date, appointment.AppointmentDate);
        Assert.Equal(new TimeOnly(10, 0), appointment.StartTime);
        Assert.Equal(new TimeOnly(10, 30), appointment.EndTime);

        var doctorUserId = db.Doctors.Single(d => d.Id == doctorId).UserId;
        Assert.Contains(db.Notifications, n =>
            n.UserId == doctorUserId && n.TemplateKey == "Notif_NewAppointment");
    }

    [Fact]
    public async Task Patient_Cancel_SetsStatusCancelledAndNotifiesDoctor()
    {
        var date = DateOnly.FromDateTime(DateTime.Now).AddDays(1);
        var (doctorId, scheduleId) = await CreateApprovedDoctorAsync(date);

        string patientEmail = "patient-" + Guid.NewGuid().ToString("N") + "@test.local";
        var patient = NewClient();

        await RegisterAsync(patient, "/Account/RegisterPatient", new Dictionary<string, string>
        {
            ["FullName"] = "Integration Patient",
            ["Email"] = patientEmail,
            ["PhoneNumber"] = "01012345678",
            ["DateOfBirth"] = "1999-05-20",
            ["Password"] = "Patient@12345",
            ["ConfirmPassword"] = "Patient@12345"
        });
        await LoginAsync(patient, patientEmail, "Patient@12345");

        string bookPath = "/Booking/Book/" + doctorId;
        string page = await patient.GetStringAsync(bookPath);

        var bookForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["DoctorId"] = doctorId.ToString(),
            ["Date"] = date.ToString("yyyy-MM-dd"),
            ["ScheduleId"] = scheduleId.ToString(),
            ["StartTime"] = "10:00:00",
            ["PatientNotes"] = "Integration test cancel",
            ["__RequestVerificationToken"] = ReadToken(page, bookPath)
        });

        var bookResponse = await patient.PostAsync(bookPath, bookForm);
        Assert.Equal(HttpStatusCode.Redirect, bookResponse.StatusCode);

        int appointmentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            appointmentId = db.Appointments.Single(a => a.DoctorId == doctorId).Id;
        }

        string freshPage = await patient.GetStringAsync(bookPath);
        var cancelForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ReadToken(freshPage, bookPath)
        });

        var cancelResponse = await patient.PostAsync("/Booking/Cancel/" + appointmentId, cancelForm);
        Assert.Equal(HttpStatusCode.Redirect, cancelResponse.StatusCode);

        using var checkScope = _factory.Services.CreateScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Equal(AppointmentStatus.Cancelled, checkDb.Appointments.Single(a => a.Id == appointmentId).Status);

        var doctorUserId = checkDb.Doctors.Single(d => d.Id == doctorId).UserId;
        Assert.Contains(checkDb.Notifications, n =>
            n.UserId == doctorUserId && n.TemplateKey == "Notif_AppointmentCancelled");
    }
}
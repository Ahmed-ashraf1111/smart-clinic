using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;

namespace SmartClinic.Tests;

public class DoctorApprovalIntegrationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public DoctorApprovalIntegrationTests(TestWebAppFactory factory)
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

    private async Task RegisterDoctorAsync(string email, string password)
    {
        var client = NewClient();
        string html = await client.GetStringAsync("/Account/RegisterDoctor");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FullName"] = "Integration Doctor",
            ["Email"] = email,
            ["PhoneNumber"] = "01012345678",
            ["DateOfBirth"] = "1985-03-10",
            ["Password"] = password,
            ["ConfirmPassword"] = password,
            ["SpecialtyId"] = "1",
            ["Title"] = "0",
            ["LicenseNumber"] = "LIC-" + Guid.NewGuid().ToString("N").Substring(0, 8),
            ["YearsOfExperience"] = "5",
            ["Bio"] = "",
            ["__RequestVerificationToken"] = ReadToken(html, "/Account/RegisterDoctor")
        });

        var response = await client.PostAsync("/Account/RegisterDoctor", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task<HttpClient> LoginAdminAsync()
    {
        var client = NewClient();
        string html = await client.GetStringAsync("/Account/Login");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@smartclinic.com",
            ["Password"] = "Admin@12345",
            ["__RequestVerificationToken"] = ReadToken(html, "/Account/Login")
        });

        var response = await client.PostAsync("/Account/Login", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        return client;
    }

    [Fact]
    public async Task Admin_Approve_ChangesDoctorStatusToApproved()
    {
        string email = "doctor-" + Guid.NewGuid().ToString("N") + "@test.local";
        await RegisterDoctorAsync(email, "Doctor@12345");

        var admin = await LoginAdminAsync();
        string page = await admin.GetStringAsync("/DoctorRequests");

        // Find the row of this doctor, then the id inside the Approve form that follows it.
        int rowStart = page.IndexOf(email, StringComparison.Ordinal);
        Assert.True(rowStart >= 0, "Doctor row not found");

        string fromRow = page.Substring(rowStart);
        int approveStart = fromRow.IndexOf("action=\"/DoctorRequests/Approve\"", StringComparison.Ordinal);
        Assert.True(approveStart >= 0, "Approve form not found");

        string fromApprove = fromRow.Substring(approveStart);
        Match id = Regex.Match(fromApprove, "name=\"id\" value=\"(\\d+)\"");
        Assert.True(id.Success, "Doctor id not found");

        int doctorId = int.Parse(id.Groups[1].Value);

        // The doctor must be pending before the approval.
        Assert.Equal(DoctorApprovalStatus.Pending, GetApprovalStatus(doctorId));

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["id"] = doctorId.ToString(),
            ["__RequestVerificationToken"] = ReadToken(page, "/DoctorRequests/Approve")
        });

        var response = await admin.PostAsync("/DoctorRequests/Approve", form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(DoctorApprovalStatus.Approved, GetApprovalStatus(doctorId));
    }

    private DoctorApprovalStatus GetApprovalStatus(int doctorId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return db.Doctors.Single(d => d.Id == doctorId).ApprovalStatus;
    }
}
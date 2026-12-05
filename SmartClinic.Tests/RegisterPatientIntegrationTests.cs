using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartClinic.Tests;

public class RegisterPatientIntegrationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public RegisterPatientIntegrationTests(TestWebAppFactory factory)
    {
        _factory = factory;
    }

    // Reads the anti-forgery token of the form with the given action (the page has a second one in the language form).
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

    [Fact]
    public async Task RegisterPatient_WithValidData_CreatesUserInDatabase()
    {
        string email = "patient-" + Guid.NewGuid().ToString("N") + "@test.local";
        string password = "Patient@12345";

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        string html = await client.GetStringAsync("/Account/RegisterPatient");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FullName"] = "Integration Patient",
            ["Email"] = email,
            ["PhoneNumber"] = "01012345678",
            ["DateOfBirth"] = "1999-05-20",
            ["Password"] = password,
            ["ConfirmPassword"] = password,
            ["__RequestVerificationToken"] = ReadToken(html, "/Account/RegisterPatient")
        });

        var response = await client.PostAsync("/Account/RegisterPatient", form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // The new user must now be able to log in.
        string loginHtml = await client.GetStringAsync("/Account/Login");
        var loginForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = ReadToken(loginHtml, "/Account/Login")
        });

        var loginResponse = await client.PostAsync("/Account/Login", loginForm);

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
    }
}
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartClinic.Tests;

public class AdminLoginIntegrationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public AdminLoginIntegrationTests(TestWebAppFactory factory)
    {
        _factory = factory;
    }

    // Reads the anti-forgery token of the login form (the page has a second one in the language form).
    private static string ReadLoginToken(string html)
    {
        int formStart = html.IndexOf("action=\"/Account/Login\"", StringComparison.Ordinal);
        Assert.True(formStart >= 0, "Login form not found");

        Match match = Regex.Match(
            html.Substring(formStart),
            "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, "Anti-forgery token not found");

        return match.Groups[1].Value;
    }

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        string html = await client.GetStringAsync("/Account/Login");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = ReadLoginToken(html)
        });

        var response = await client.PostAsync("/Account/Login", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        return client;
    }

    [Fact]
    public async Task Admin_AfterLogin_CanOpenDashboard()
    {
        var client = await LoginAsync("admin@smartclinic.com", "Admin@12345");

        var response = await client.GetAsync("/Admin/Dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_StaysOnLoginPage()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        string html = await client.GetStringAsync("/Account/Login");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@smartclinic.com",
            ["Password"] = "Wrong@12345",
            ["__RequestVerificationToken"] = ReadLoginToken(html)
        });

        var response = await client.PostAsync("/Account/Login", form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
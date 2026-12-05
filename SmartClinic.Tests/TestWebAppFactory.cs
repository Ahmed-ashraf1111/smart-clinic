using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SmartClinic.Tests;

// Starts the real site against a separate LocalDB database, so the development data is never touched.
public class TestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            "Server=(localdb)\\MSSQLLocalDB;Database=SmartClinicTestDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true");
    }
}
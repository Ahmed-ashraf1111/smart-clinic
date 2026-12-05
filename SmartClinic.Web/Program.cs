using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Data;
using SmartClinic.Web.Models;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Read the connection string from appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity with roles and password rules
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Pages used when the user is not logged in or not allowed
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
// Check the security stamp every minute so a deactivated account is signed out soon
builder.Services.Configure<Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

// One policy per permission: admin always passes, staff need the matching claim
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in Permissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireAssertion(context =>
            context.User.IsInRole(AppRoles.Admin) ||
            context.User.HasClaim(Permissions.ClaimType, permission)));
    }
});

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddSignalR();
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "en", "ar" };

    options.SetDefaultCulture("en")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);

    options.RequestCultureProviders.Clear();
    options.RequestCultureProviders.Add(new CookieRequestCultureProvider());
});

var app = builder.Build();

// Add the first data (roles, admin, specialties) when the app starts
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
    await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Users with a temporary password can only open the change password page
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var path = context.Request.Path;

        var isAllowedPath =
            path.StartsWithSegments("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/Logout", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Culture", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/css") ||
            path.StartsWithSegments("/js") ||
            path.StartsWithSegments("/lib") ||
            path.StartsWithSegments("/models");

        if (!isAllowedPath)
        {
            var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.GetUserAsync(context.User);

            if (user != null && user.MustChangePassword)
            {
                context.Response.Redirect("/Account/ChangePassword");
                return;
            }
        }
    }

    await next();
});

// Doctors who are not approved yet can only open the status page
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true && context.User.IsInRole(AppRoles.Doctor))
    {
        var path = context.Request.Path;

        var isAllowedPath =
            path.StartsWithSegments("/Doctor/Status", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/Logout", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Culture", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/css") ||
            path.StartsWithSegments("/js") ||
            path.StartsWithSegments("/lib") ||
            path.StartsWithSegments("/models");

        if (!isAllowedPath)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = context.RequestServices.GetRequiredService<ApplicationDbContext>();

            var approvalStatus = await db.Doctors
                .Where(d => d.UserId == userId)
                .Select(d => (DoctorApprovalStatus?)d.ApprovalStatus)
                .FirstOrDefaultAsync();

            if (approvalStatus != null && approvalStatus != DoctorApprovalStatus.Approved)
            {
                context.Response.Redirect("/Doctor/Status");
                return;
            }
        }
    }

    await next();
});

app.MapStaticAssets();

app.MapHub<SmartClinic.Web.Hubs.NotificationHub>("/hubs/notifications");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
public partial class Program { }

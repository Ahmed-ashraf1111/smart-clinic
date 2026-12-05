using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartClinic.Web.Models;

namespace SmartClinic.Web.Data
{
    // Adds the first data the application needs: roles, admin account and specialties
    public static class DbSeeder
    {
        // Default admin account for development, the password must be changed later
        private const string AdminEmail = "admin@smartclinic.com";
        private const string AdminPassword = "Admin@12345";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Apply any pending migrations before adding data
            await context.Database.MigrateAsync();

            await SeedRolesAsync(roleManager);
            await SeedAdminAsync(userManager, services.GetRequiredService<IConfiguration>()["Seed:AdminPassword"] ?? AdminPassword);
            await SeedSpecialtiesAsync(context);
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roles =
            {
                AppRoles.Admin,
                AppRoles.Staff,
                AppRoles.Doctor,
                AppRoles.Patient
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, string adminPassword)
        {
            var existingAdmin = await userManager.FindByEmailAsync(AdminEmail);
            if (existingAdmin != null)
            {
                return;
            }

            var admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                FullName = "System Admin",
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException("Could not create the admin account: " + errors);
            }

            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }

        private static async Task SeedSpecialtiesAsync(ApplicationDbContext context)
        {
            // Specialties are added only once
            if (await context.Specialties.AnyAsync())
            {
                return;
            }

            var specialties = new List<Specialty>
            {
                // Head
                Create("Neurology", "المخ والأعصاب", BodyRegion.Head),
                Create("Neurosurgery", "جراحة المخ والأعصاب", BodyRegion.Head),
                Create("Ophthalmology", "طب وجراحة العيون", BodyRegion.Head),
                Create("Otolaryngology (ENT)", "الأنف والأذن والحنجرة", BodyRegion.Head),
                Create("Psychiatry", "الطب النفسي", BodyRegion.Head),
                Create("Dentistry", "طب الأسنان", BodyRegion.Head),
                Create("Oral and Maxillofacial Surgery", "جراحة الفم والوجه والفكين", BodyRegion.Head),

                // Chest
                Create("Cardiology", "القلب والأوعية الدموية", BodyRegion.Chest),
                Create("Cardiothoracic Surgery", "جراحة القلب والصدر", BodyRegion.Chest),
                Create("Pulmonology", "الأمراض الصدرية", BodyRegion.Chest),
                Create("Breast Surgery", "جراحة الثدي", BodyRegion.Chest),

                // Abdomen
                Create("Gastroenterology and Hepatology", "الجهاز الهضمي والكبد", BodyRegion.Abdomen),
                Create("General Surgery", "الجراحة العامة", BodyRegion.Abdomen),
                Create("Urology", "المسالك البولية", BodyRegion.Abdomen),
                Create("Nephrology", "أمراض الكلى", BodyRegion.Abdomen),
                Create("Obstetrics and Gynecology", "النساء والتوليد", BodyRegion.Abdomen),
                Create("Infertility and IVF", "العقم وأطفال الأنابيب", BodyRegion.Abdomen),
                Create("Bariatric Surgery", "جراحات السمنة", BodyRegion.Abdomen),

                // Arms
                Create("Hand and Upper Limb Surgery", "جراحة اليد والطرف العلوي", BodyRegion.Arms),
                Create("Plastic and Reconstructive Surgery", "جراحة التجميل والترميم", BodyRegion.Arms),

                // Legs, orthopedics belongs to both arms and legs
                Create("Orthopedics and Traumatology", "جراحة العظام والكسور", BodyRegion.Arms | BodyRegion.Legs),
                Create("Vascular Surgery", "جراحة الأوعية الدموية", BodyRegion.Legs),
                Create("Sports Medicine", "الطب الرياضي", BodyRegion.Legs),
                Create("Physical Medicine and Rehabilitation", "الطب الطبيعي والتأهيل", BodyRegion.Legs),

                // General, not tied to a body part
                Create("Family Medicine", "طب الأسرة", BodyRegion.General),
                Create("Internal Medicine", "الباطنة", BodyRegion.General),
                Create("Pediatrics", "طب الأطفال", BodyRegion.General),
                Create("Neonatology", "حديثي الولادة", BodyRegion.General),
                Create("Dermatology and Venereology", "الجلدية والتناسلية", BodyRegion.General),
                Create("Endocrinology and Diabetes", "الغدد الصماء والسكر", BodyRegion.General),
                Create("Hematology", "أمراض الدم", BodyRegion.General),
                Create("Oncology", "الأورام", BodyRegion.General),
                Create("Infectious Diseases", "الأمراض المعدية", BodyRegion.General),
                Create("Allergy and Immunology", "الحساسية والمناعة", BodyRegion.General),
                Create("Rheumatology", "الروماتيزم", BodyRegion.General),
                Create("Geriatrics", "طب المسنين", BodyRegion.General),
                Create("Clinical Nutrition", "التغذية العلاجية", BodyRegion.General),
                Create("Pain Management", "علاج الألم", BodyRegion.General)
            };

            context.Specialties.AddRange(specialties);
            await context.SaveChangesAsync();
        }

        // Small helper to keep the list above short and readable
        private static Specialty Create(string name, string nameAr, BodyRegion region)
        {
            return new Specialty
            {
                Name = name,
                NameAr = nameAr,
                BodyRegion = region
            };
        }
    }
}
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data shown and edited on the doctor profile page
    public class DoctorProfileViewModel
    {
        public string FullName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        // Current values shown in the info form
        public string? Bio { get; set; }

        public int YearsOfExperience { get; set; }

        // The uploaded image file, optional
        [Display(Name = "Profile image")]
        public IFormFile? ImageFile { get; set; }
    }
}
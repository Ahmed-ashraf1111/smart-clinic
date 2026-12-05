using Microsoft.AspNetCore.Mvc.Rendering;
using SmartClinic.Web.Models;
using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    public class RegisterDoctorViewModel
    {
        [Display(Name = nameof(SharedResource.FullName), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.FullNameRequired))]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.Email), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailRequired))]
        [EmailAddress(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailInvalid))]
        public string Email { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.PhoneNumber), ResourceType = typeof(SharedResource))]
        [Phone(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.PhoneInvalid))]
        public string? PhoneNumber { get; set; }

        [Display(Name = nameof(SharedResource.DateOfBirth), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.DateOfBirthRequired))]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = nameof(SharedResource.Specialty), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.SpecialtyRequired))]
        public int? SpecialtyId { get; set; }

        [Display(Name = nameof(SharedResource.DoctorTitleLabel), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.TitleRequired))]
        public DoctorTitle? Title { get; set; }

        [Display(Name = nameof(SharedResource.LicenseNumber), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.LicenseRequired))]
        [StringLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.YearsOfExperience), ResourceType = typeof(SharedResource))]
        [Range(0, 60, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.YearsRange))]
        public int YearsOfExperience { get; set; }

        [Display(Name = nameof(SharedResource.Bio), ResourceType = typeof(SharedResource))]
        [StringLength(1000)]
        public string? Bio { get; set; }

        [Display(Name = nameof(SharedResource.Password), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.PasswordRequired))]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.ConfirmPassword), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ConfirmPasswordRequired))]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.PasswordsDoNotMatch))]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Filled by the controller to show the specialties dropdown
        public List<SelectListItem> Specialties { get; set; } = new();
    }
}
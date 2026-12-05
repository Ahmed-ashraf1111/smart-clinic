using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Bio and years of experience edited from the doctor profile page
    public class EditProfileInfoViewModel
    {
        [MaxLength(1000, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ProfileBioTooLong))]
        [Display(Name = nameof(SharedResource.Bio), ResourceType = typeof(SharedResource))]
        public string? Bio { get; set; }

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ProfileYearsRequired))]
        [Range(0, 60, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ProfileYearsRange))]
        [Display(Name = nameof(SharedResource.YearsOfExperience), ResourceType = typeof(SharedResource))]
        public int? YearsOfExperience { get; set; }
    }
}
using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    public class CreateStaffViewModel
    {
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.FullNameRequired))]
        [StringLength(100)]
        [Display(Name = nameof(SharedResource.FullName), ResourceType = typeof(SharedResource))]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailRequired))]
        [EmailAddress(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailInvalid))]
        [Display(Name = nameof(SharedResource.Email), ResourceType = typeof(SharedResource))]
        public string Email { get; set; } = string.Empty;

        // Temporary password, the staff member must change it at the first login
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.TemporaryPasswordRequired))]
        [DataType(DataType.Password)]
        [Display(Name = nameof(SharedResource.TemporaryPassword), ResourceType = typeof(SharedResource))]
        public string TemporaryPassword { get; set; } = string.Empty;

        // Names of the permissions ticked by the admin
        public List<string> SelectedPermissions { get; set; } = new();
    }
}
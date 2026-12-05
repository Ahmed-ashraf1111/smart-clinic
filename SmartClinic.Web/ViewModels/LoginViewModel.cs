using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailRequired))]
        [EmailAddress(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.EmailInvalid))]
        [Display(Name = nameof(SharedResource.Email), ResourceType = typeof(SharedResource))]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.PasswordRequired))]
        [DataType(DataType.Password)]
        [Display(Name = nameof(SharedResource.Password), ResourceType = typeof(SharedResource))]
        public string Password { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.RememberMe), ResourceType = typeof(SharedResource))]
        public bool RememberMe { get; set; }
    }
}
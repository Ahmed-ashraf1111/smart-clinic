using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data for the change password page
    public class ChangePasswordViewModel
    {
        [Display(Name = nameof(SharedResource.CurrentPassword), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.CurrentPasswordRequired))]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.NewPassword), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.NewPasswordRequired))]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Display(Name = nameof(SharedResource.ConfirmNewPassword), ResourceType = typeof(SharedResource))]
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ConfirmNewPasswordRequired))]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.PasswordsDoNotMatch))]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
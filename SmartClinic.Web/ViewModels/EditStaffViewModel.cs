using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    public class EditStaffViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        // Shown as read-only text, only the permissions can be changed
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        // Names of the permissions ticked by the admin
        public List<string> SelectedPermissions { get; set; } = new();
    }
}
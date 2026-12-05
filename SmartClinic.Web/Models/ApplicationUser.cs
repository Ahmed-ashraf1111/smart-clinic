using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SmartClinic.Web.Models
{
    // Base user for patients, doctors, admin and staff
    // Email, password and phone number already exist in IdentityUser
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        public DateTime? DateOfBirth { get; set; }

        // Used to deactivate a staff account instead of deleting it
        public bool IsActive { get; set; } = true;

        // True for staff accounts created by the admin with a temporary password
        public bool MustChangePassword { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
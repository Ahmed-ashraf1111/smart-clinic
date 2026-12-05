using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.Models
{
    // Notification stored for a user and also pushed live with SignalR
    public class Notification
    {
        public int Id { get; set; }

        // The user who receives the notification
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public NotificationType Type { get; set; }

        [Required]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(300)]
        public string Message { get; set; } = string.Empty;

        // Name of the text template used to show the notification in the reader's language
        // Old notifications have no key and are shown with Title and Message as stored
        [MaxLength(60)]
        public string? TemplateKey { get; set; }

        // Values for the template, separated by the character U+001F
        [MaxLength(400)]
        public string? Parameters { get; set; }

        // Page the user opens when clicking the notification
        [MaxLength(200)]
        public string? Link { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
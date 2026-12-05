using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.Models
{
    // Rating left by a patient after a completed appointment
    public class Review
    {
        public int Id { get; set; }

        // One review per appointment
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        public int DoctorId { get; set; }
        public Doctor? Doctor { get; set; }

        [Required]
        public string PatientId { get; set; } = string.Empty;
        public ApplicationUser? Patient { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(500)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.Models
{
    // Complaint submitted by a patient against a doctor
    public class Complaint
    {
        public int Id { get; set; }

        [Required]
        public string PatientId { get; set; } = string.Empty;
        public ApplicationUser? Patient { get; set; }

        public int DoctorId { get; set; }
        public Doctor? Doctor { get; set; }

        // Optional link to the appointment the complaint is about
        public int? AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        [Required]
        [MaxLength(100)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

        // Reply written by the admin or the staff member who reviewed it
        [MaxLength(1000)]
        public string? Response { get; set; }

        public string? ReviewedById { get; set; }
        public ApplicationUser? ReviewedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }
    }
}
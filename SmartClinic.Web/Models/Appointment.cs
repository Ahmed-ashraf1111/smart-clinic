using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartClinic.Web.Models
{
    // A booking made by a patient with a doctor
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public string PatientId { get; set; } = string.Empty;
        public ApplicationUser? Patient { get; set; }

        public int DoctorId { get; set; }
        public Doctor? Doctor { get; set; }

        // Null when the consultation is online
        public int? ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        public DateOnly AppointmentDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        // Price is copied at booking time so old bookings do not change
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [MaxLength(500)]
        public string? PatientNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // A patient can review the doctor only after the appointment is completed
        public Review? Review { get; set; }
    }
}
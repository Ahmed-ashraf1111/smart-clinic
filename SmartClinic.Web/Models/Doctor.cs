using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.Models
{
    // Doctor profile, linked one to one with an ApplicationUser account
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public int SpecialtyId { get; set; }
        public Specialty? Specialty { get; set; }

        // Professional level shown on the doctor profile
        public DoctorTitle Title { get; set; } = DoctorTitle.Specialist;

        [Required]
        [MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Bio { get; set; }

        [Range(0, 60)]
        public int YearsOfExperience { get; set; }

        [MaxLength(300)]
        public string? ProfileImageUrl { get; set; }

        // New doctors stay pending until the admin or staff approve them
        public DoctorApprovalStatus ApprovalStatus { get; set; } = DoctorApprovalStatus.Pending;

        // Stored here so we can check low ratings without reading all reviews
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Clinic> Clinics { get; set; } = new List<Clinic>();
        public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
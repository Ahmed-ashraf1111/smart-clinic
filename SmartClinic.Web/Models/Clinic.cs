using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.Models
{
    // Physical clinic where doctors see patients
    public class Clinic
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [MaxLength(60)]
        public string City { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Phone { get; set; }

        // Optional coordinates, can be used later to show a map
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // A clinic can have many doctors and a doctor can work in many clinics
        public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();

        public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
    }
}
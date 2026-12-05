using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartClinic.Web.Models
{
    // One working period of a doctor on a specific day of the week
    public class DoctorSchedule
    {
        public int Id { get; set; }

        public int DoctorId { get; set; }
        public Doctor? Doctor { get; set; }

        // Null when the consultation is online
        public int? ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        // Length of each appointment slot in minutes
        [Range(10, 120)]
        public int SlotDurationMinutes { get; set; } = 30;

        public ConsultationType ConsultationType { get; set; } = ConsultationType.InClinic;

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 100000)]
        public decimal Price { get; set; }

        // Meeting link, used only for online consultations
        [MaxLength(300)]
        public string? OnlineMeetingUrl { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
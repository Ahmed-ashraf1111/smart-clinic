using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data posted from the booking page
    public class BookAppointmentViewModel
    {
        public int DoctorId { get; set; }

        public DateOnly Date { get; set; }

        public int ScheduleId { get; set; }

        public TimeOnly StartTime { get; set; }

        [MaxLength(500, ErrorMessage = "The notes must be 500 characters or fewer.")]
        public string? PatientNotes { get; set; }
    }
}
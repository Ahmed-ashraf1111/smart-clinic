using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // One appointment row on the doctor's appointments page
    public class DoctorAppointmentItemViewModel
    {
        public int Id { get; set; }

        public string PatientName { get; set; } = string.Empty;

        public string? ClinicName { get; set; }

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        public decimal Price { get; set; }

        public AppointmentStatus Status { get; set; }

        public string? PatientNotes { get; set; }

        // True when the doctor can still confirm or reject this appointment
        public bool CanConfirm { get; set; }

        // True when the doctor can mark this appointment as completed
        public bool CanComplete { get; set; }
    }
}
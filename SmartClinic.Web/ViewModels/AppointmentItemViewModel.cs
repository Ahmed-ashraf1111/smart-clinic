using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // One appointment row on the patient's "My appointments" page
    public class AppointmentItemViewModel
    {
        public int Id { get; set; }

        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public string? ClinicName { get; set; }

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        public decimal Price { get; set; }

        public AppointmentStatus Status { get; set; }

        // True when the patient can still cancel this appointment
        public bool CanCancel { get; set; }

        // True when the appointment is completed and the patient has not reviewed it yet
        public bool CanReview { get; set; }

        // True when the appointment is completed and the patient has not sent a complaint about it yet
        public bool CanComplain { get; set; }

        // Status of the complaint the patient sent about this appointment, null when there is none
        public ComplaintStatus? ComplaintState { get; set; }

        // The staff reply to that complaint, null until staff write one
        public string? ComplaintResponse { get; set; }
    }
}
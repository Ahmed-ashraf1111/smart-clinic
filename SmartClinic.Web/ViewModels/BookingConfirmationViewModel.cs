using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // Data shown on the booking confirmation page
    public class BookingConfirmationViewModel
    {
        public int Id { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public string? ClinicName { get; set; }

        public string? ClinicAddress { get; set; }

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        public decimal Price { get; set; }

        public AppointmentStatus Status { get; set; }

        public string? PatientNotes { get; set; }
    }
}
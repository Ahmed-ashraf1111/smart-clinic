using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // Appointments page of one doctor, seen by the staff
    public class StaffDoctorAppointmentsDetailsViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string SpecialtyName { get; set; } = string.Empty;

        public string SpecialtyNameAr { get; set; } = string.Empty;

        public List<StaffAppointmentItemViewModel> Appointments { get; set; } = new();
    }

    // One appointment row: the patient shows with the first name only
    public class StaffAppointmentItemViewModel
    {
        public int Id { get; set; }

        public string PatientFirstName { get; set; } = string.Empty;

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        public AppointmentStatus Status { get; set; }
    }
}
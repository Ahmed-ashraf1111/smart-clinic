namespace SmartClinic.Web.ViewModels
{
    // One row in the staff appointments page: a doctor with his appointments count
    public class StaffDoctorAppointmentsViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string SpecialtyName { get; set; } = string.Empty;

        public string SpecialtyNameAr { get; set; } = string.Empty;

        public int PendingCount { get; set; }

        public int TotalCount { get; set; }
    }
}
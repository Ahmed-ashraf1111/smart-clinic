namespace SmartClinic.Web.ViewModels
{
    // One row of the doctors table on the reports page
    public class DoctorReportItemViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public int TotalAppointments { get; set; }

        public int CompletedAppointments { get; set; }

        public double AverageRating { get; set; }

        public int ReviewsCount { get; set; }
    }
}
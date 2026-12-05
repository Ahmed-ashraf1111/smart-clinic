namespace SmartClinic.Web.ViewModels
{
    // Numbers shown on the doctor dashboard
    public class DoctorDashboardViewModel
    {
        public int TodayAppointments { get; set; }

        public int PendingAppointments { get; set; }

        public int CompletedAppointments { get; set; }

        public double AverageRating { get; set; }

        public int ReviewsCount { get; set; }

        // Daily appointment counts for the chart (last 7 days)
        public List<string> ChartLabels { get; set; } = new();

        public List<int> ChartValues { get; set; } = new();
    }
}
namespace SmartClinic.Web.ViewModels
{
    // Numbers shown on the admin dashboard
    public class AdminDashboardViewModel
    {
        public int ApprovedDoctors { get; set; }

        public int PendingDoctorRequests { get; set; }

        public int PendingAppointments { get; set; }

        public int ConfirmedAppointments { get; set; }

        public int CompletedAppointments { get; set; }

        public int OpenComplaints { get; set; }
    }
}
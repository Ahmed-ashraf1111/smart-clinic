namespace SmartClinic.Web.ViewModels
{
    // Totals and the doctors table shown on the reports page
    public class ReportsViewModel
    {
        public int ApprovedDoctors { get; set; }

        public int PendingAppointments { get; set; }

        public int ConfirmedAppointments { get; set; }

        public int CompletedAppointments { get; set; }

        public int CancelledAppointments { get; set; }

        public int TotalComplaints { get; set; }

        public List<DoctorReportItemViewModel> Doctors { get; set; } = new();
    }
}
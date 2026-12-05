namespace SmartClinic.Web.ViewModels
{
    // One complaint card in the staff complaints list
    public class StaffComplaintItemViewModel
    {
        public int Id { get; set; }

        public string Subject { get; set; } = string.Empty;

        public string PatientName { get; set; } = string.Empty;

        public string DoctorName { get; set; } = string.Empty;

        public SmartClinic.Web.Models.ComplaintStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
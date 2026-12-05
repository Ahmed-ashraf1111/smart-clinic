using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Details of one complaint plus the reply form used by the staff
    public class StaffComplaintDetailsViewModel
    {
        public int Id { get; set; }

        public string Subject { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string PatientName { get; set; } = string.Empty;

        public string DoctorName { get; set; } = string.Empty;

        public DateOnly? AppointmentDate { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public string? ReviewedByName { get; set; }

        // Reply form fields
        public SmartClinic.Web.Models.ComplaintStatus Status { get; set; }

        [MaxLength(1000, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ComplaintReplyTooLong))]
        public string? Response { get; set; }
    }
}
using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data shown and posted by the complaint form of one completed appointment
    public class ComplaintFormViewModel
    {
        public int AppointmentId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public DateOnly AppointmentDate { get; set; }

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.SubjectRequired))]
        [MaxLength(100, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.SubjectTooLong))]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.DescriptionRequired))]
        [MaxLength(1000, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.DescriptionTooLong))]
        public string Description { get; set; } = string.Empty;
    }
}
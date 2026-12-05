using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data shown and posted by the review form of one completed appointment
    public class ReviewFormViewModel
    {
        public int AppointmentId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public DateOnly AppointmentDate { get; set; }

        [Range(1, 5, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.RatingRequired))]
        public int Rating { get; set; }

        [MaxLength(500, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.CommentTooLong))]
        public string? Comment { get; set; }
    }
}
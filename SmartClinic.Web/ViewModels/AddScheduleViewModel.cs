using SmartClinic.Web.Models;
using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data entered by the doctor when adding working periods
    public class AddScheduleViewModel : IValidatableObject
    {
        // The selected days, one schedule row is created for each day
        public List<DayOfWeek> Days { get; set; } = new();

        public ConsultationType ConsultationType { get; set; } = ConsultationType.InClinic;

        // Required only for in clinic consultations
        public int? ClinicId { get; set; }

        [Display(Name = nameof(SharedResource.ScheduleStartTimeLabel), ResourceType = typeof(SharedResource))]
        public TimeOnly StartTime { get; set; } = new TimeOnly(9, 0);

        [Display(Name = nameof(SharedResource.ScheduleEndTimeLabel), ResourceType = typeof(SharedResource))]
        public TimeOnly EndTime { get; set; } = new TimeOnly(17, 0);

        [Range(10, 120, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ScheduleSlotRange))]
        [Display(Name = nameof(SharedResource.ScheduleSlotDurationLabel), ResourceType = typeof(SharedResource))]
        public int SlotDurationMinutes { get; set; } = 30;

        [Range(0, 100000, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.SchedulePriceRange))]
        [Display(Name = nameof(SharedResource.SchedulePriceLabel), ResourceType = typeof(SharedResource))]
        public decimal Price { get; set; }

        // Meeting link, required only for online consultations
        [MaxLength(300, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ScheduleLinkTooLong))]
        [Display(Name = nameof(SharedResource.ScheduleMeetingLinkLabel), ResourceType = typeof(SharedResource))]
        public string? OnlineMeetingUrl { get; set; }

        // Clinics of the doctor, filled by the controller for the dropdown
        public List<DoctorClinicViewModel> Clinics { get; set; } = new();

        // Checks that depend on more than one field
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Days.Count == 0)
            {
                yield return new ValidationResult(SmartClinic.Web.Resources.SharedResource.ChooseAtLeastOneDay, new[] { nameof(Days) });
            }

            if (EndTime <= StartTime)
            {
                yield return new ValidationResult(SmartClinic.Web.Resources.SharedResource.EndTimeAfterStart, new[] { nameof(EndTime) });
            }
            else if ((EndTime - StartTime).TotalMinutes < SlotDurationMinutes)
            {
                yield return new ValidationResult(SmartClinic.Web.Resources.SharedResource.PeriodShorterThanSlot, new[] { nameof(EndTime) });
            }

            if (ConsultationType == ConsultationType.InClinic && ClinicId == null)
            {
                yield return new ValidationResult(SmartClinic.Web.Resources.SharedResource.ChooseAClinicMessage, new[] { nameof(ClinicId) });
            }

            if (ConsultationType == ConsultationType.Online)
            {
                var isValidLink = Uri.TryCreate(OnlineMeetingUrl, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

                if (!isValidLink)
                {
                    yield return new ValidationResult(SmartClinic.Web.Resources.SharedResource.EnterValidMeetingLink, new[] { nameof(OnlineMeetingUrl) });
                }
            }
        }
    }
}
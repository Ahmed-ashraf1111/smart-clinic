using SmartClinic.Web.Resources;
using System.ComponentModel.DataAnnotations;

namespace SmartClinic.Web.ViewModels
{
    // Data entered by the doctor when adding a new clinic
    public class AddClinicViewModel
    {
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldRequired))]
        [MaxLength(100, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldTooLong))]
        [Display(Name = nameof(SharedResource.ClinicNameLabel), ResourceType = typeof(SharedResource))]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldRequired))]
        [MaxLength(200, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldTooLong))]
        [Display(Name = nameof(SharedResource.ClinicAddressLabel), ResourceType = typeof(SharedResource))]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldRequired))]
        [MaxLength(60, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldTooLong))]
        [Display(Name = nameof(SharedResource.ClinicCityLabel), ResourceType = typeof(SharedResource))]
        public string City { get; set; } = string.Empty;

        [MaxLength(20, ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = nameof(SharedResource.ClinicFieldTooLong))]
        [Display(Name = nameof(SharedResource.ClinicPhoneLabel), ResourceType = typeof(SharedResource))]
        public string? Phone { get; set; }
    }
}
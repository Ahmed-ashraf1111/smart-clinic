namespace SmartClinic.Web.ViewModels
{
    // Data shown on the public doctor page
    public class DoctorDetailsViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public string Title { get; set; } = string.Empty;

        public int YearsOfExperience { get; set; }

        public string? Bio { get; set; }

        public string? ProfileImageUrl { get; set; }

        public double AverageRating { get; set; }

        public int ReviewsCount { get; set; }

        public List<DoctorClinicViewModel> Clinics { get; set; } = new List<DoctorClinicViewModel>();

        public List<ScheduleItemViewModel> Schedules { get; set; } = new List<ScheduleItemViewModel>();
    }
}
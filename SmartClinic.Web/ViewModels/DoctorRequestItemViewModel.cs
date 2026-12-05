namespace SmartClinic.Web.ViewModels
{
    // One pending doctor in the review page
    public class DoctorRequestItemViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string LicenseNumber { get; set; } = string.Empty;
        public int YearsOfExperience { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
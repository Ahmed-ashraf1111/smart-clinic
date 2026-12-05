namespace SmartClinic.Web.ViewModels
{
    // One row in the manage doctors table
    public class ManageDoctorItemViewModel
    {
        public int DoctorId { get; set; }

        // Needed because the account is what gets activated or deactivated
        public string UserId { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
        public string SpecialtyNameAr { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
        public bool IsActive { get; set; }
    }
}
namespace SmartClinic.Web.ViewModels
{
    // One row in the staff reviews page: a doctor with his rating summary
    public class DoctorReviewSummaryViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string SpecialtyName { get; set; } = string.Empty;

        public string SpecialtyNameAr { get; set; } = string.Empty;

        public double AverageRating { get; set; }

        public int ReviewsCount { get; set; }
    }
}
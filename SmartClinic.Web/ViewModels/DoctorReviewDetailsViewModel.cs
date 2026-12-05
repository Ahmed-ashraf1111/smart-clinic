namespace SmartClinic.Web.ViewModels
{
    // Reviews page of one doctor, seen by the staff
    public class DoctorReviewDetailsViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string SpecialtyName { get; set; } = string.Empty;

        public string SpecialtyNameAr { get; set; } = string.Empty;

        public double AverageRating { get; set; }

        public int ReviewsCount { get; set; }

        public List<DoctorReviewItemViewModel> Reviews { get; set; } = new();
    }

    // One review row: the patient shows with the first name only
    public class DoctorReviewItemViewModel
    {
        public int Rating { get; set; }

        public string? Comment { get; set; }

        public string PatientFirstName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
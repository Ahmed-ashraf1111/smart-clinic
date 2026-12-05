namespace SmartClinic.Web.ViewModels
{
    // One doctor card in the public doctors list
    public class DoctorCardViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
        public string SpecialtyNameAr { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int YearsOfExperience { get; set; }
        public string? ProfileImageUrl { get; set; }
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
    }
}
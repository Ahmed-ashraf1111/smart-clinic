namespace SmartClinic.Web.ViewModels
{
    // Data shown on the booking page of one doctor
    public class BookDoctorViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string SpecialtyName { get; set; } = string.Empty;

        public string? SpecialtyNameAr { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        // Number of days ahead the patient can book
        public int MaxDaysAhead { get; set; }

        // Days of the week (DayOfWeek values) where the doctor has an active period
        public List<int> WorkingDays { get; set; } = new List<int>();
    }
}
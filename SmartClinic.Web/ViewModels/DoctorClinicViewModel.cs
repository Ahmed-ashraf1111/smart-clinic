namespace SmartClinic.Web.ViewModels
{
    // One clinic shown on the doctor clinics page
    public class DoctorClinicViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string? Phone { get; set; }

        // How many doctors work in this clinic, decides if it can be edited
        public int DoctorsCount { get; set; }
    }
}
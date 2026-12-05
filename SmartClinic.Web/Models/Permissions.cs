namespace SmartClinic.Web.Models
{
    // Permissions the admin can give to a staff member
    // Each one is stored as a claim of type "Permission" on the staff account
    public static class Permissions
    {
        public const string ClaimType = "Permission";

        public const string ManageDoctors = "ManageDoctors";
        public const string ReviewDoctorRequests = "ReviewDoctorRequests";
        public const string ViewReviews = "ViewReviews";
        public const string RespondToComplaints = "RespondToComplaints";
        public const string ManageAppointments = "ManageAppointments";
        public const string ViewReports = "ViewReports";

        // Used to build the checkboxes list in the admin page
        public static readonly string[] All =
        {
            ManageDoctors,
            ReviewDoctorRequests,
            ViewReviews,
            RespondToComplaints,
            ManageAppointments,
            ViewReports
        };
    }
}
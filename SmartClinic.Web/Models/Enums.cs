namespace SmartClinic.Web.Models
{
    // Status of an appointment during its life cycle
    public enum AppointmentStatus
    {
        Pending = 0,
        Confirmed = 1,
        Cancelled = 2,
        Completed = 3
    }

    // Where the consultation takes place
    public enum ConsultationType
    {
        InClinic = 0,
        Online = 1
    }

    // Doctors must be approved before patients can see them
    public enum DoctorApprovalStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    // Status of a complaint submitted by a patient
    public enum ComplaintStatus
    {
        Open = 0,
        InReview = 1,
        Resolved = 2
    }

    // Regions of the 3D body model that a specialty is linked to
    // Flags allow one specialty to belong to more than one region
    // General (0) means the specialty is not tied to a body part
    [Flags]
    public enum BodyRegion
    {
        General = 0,
        Head = 1,
        Chest = 2,
        Abdomen = 4,
        Arms = 8,
        Legs = 16, Back = 32
    }

    // Professional level of a doctor
    public enum DoctorTitle
    {
        GeneralPractitioner = 0,
        Resident = 1,
        Specialist = 2,
        Consultant = 3,
        Lecturer = 4,
        AssistantProfessor = 5,
        Professor = 6
    }

    // Types of notifications sent to users
    public enum NotificationType
    {
        NewAppointment = 0,
        AppointmentStatusChanged = 1,
        DoctorPendingApproval = 2,
        LowDoctorRating = 3,
        NewComplaint = 4,
        ComplaintReplied = 5
    }
}
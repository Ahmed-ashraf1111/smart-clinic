using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // One working period shown on the doctor schedules page
    public class ScheduleItemViewModel
    {
        public int Id { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public int SlotDurationMinutes { get; set; }

        public ConsultationType ConsultationType { get; set; }

        // Null when the consultation is online
        public string? ClinicName { get; set; }

        public decimal Price { get; set; }

        public bool IsActive { get; set; }
    }
}
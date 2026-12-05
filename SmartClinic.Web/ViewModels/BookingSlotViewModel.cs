using SmartClinic.Web.Models;

namespace SmartClinic.Web.ViewModels
{
    // One free time slot a patient can book
    public class BookingSlotViewModel
    {
        // The working period this slot was generated from
        public int ScheduleId { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public ConsultationType ConsultationType { get; set; }

        // Null when the consultation is online
        public string? ClinicName { get; set; }

        public decimal Price { get; set; }
    }
}
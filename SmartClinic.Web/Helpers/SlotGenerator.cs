using SmartClinic.Web.Models;
using SmartClinic.Web.ViewModels;

namespace SmartClinic.Web.Helpers
{
    public static class SlotGenerator
    {
        // Builds the free slots of one day from the doctor's working periods.
        // Today and the current time are parameters so the logic can be tested.
        public static List<BookingSlotViewModel> Generate(
            IEnumerable<DoctorSchedule> schedules,
            ICollection<TimeOnly> booked,
            DateOnly date,
            DateOnly today,
            TimeOnly nowTime)
        {
            var result = new List<BookingSlotViewModel>();

            foreach (var schedule in schedules)
            {
                var start = schedule.StartTime;
                var step = TimeSpan.FromMinutes(schedule.SlotDurationMinutes);

                // Add slots while a whole slot still fits before the end of the period
                while (start.Add(step) <= schedule.EndTime && start.Add(step) > start)
                {
                    var isPast = date == today && start <= nowTime;

                    if (!isPast && !booked.Contains(start))
                    {
                        result.Add(new BookingSlotViewModel
                        {
                            ScheduleId = schedule.Id,
                            StartTime = start,
                            EndTime = start.Add(step),
                            ConsultationType = schedule.ConsultationType,
                            ClinicName = schedule.Clinic?.Name,
                            Price = schedule.Price
                        });
                    }

                    start = start.Add(step);
                }
            }

            return result.OrderBy(s => s.StartTime).ToList();
        }
    }
}
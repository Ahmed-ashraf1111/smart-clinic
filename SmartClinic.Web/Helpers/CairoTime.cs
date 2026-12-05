namespace SmartClinic.Web.Helpers
{
    // Returns the current time in Cairo, no matter which time zone the server uses.
    public static class CairoTime
    {
        private static readonly TimeZoneInfo CairoZone = FindZone();

        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, CairoZone);

        public static DateOnly Today => DateOnly.FromDateTime(Now);

        public static TimeOnly TimeNow => TimeOnly.FromDateTime(Now);

        public static DateTime ToCairo(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), CairoZone);

        private static TimeZoneInfo FindZone()
        {
            // Windows servers use the first id, Linux servers use the second one.
            string[] ids = { "Egypt Standard Time", "Africa/Cairo" };

            foreach (var id in ids)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            // Last fallback: fixed UTC+2 (no daylight saving)
            return TimeZoneInfo.CreateCustomTimeZone("Cairo", TimeSpan.FromHours(2), "Cairo", "Cairo");
        }
    }
}
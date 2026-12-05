using SmartClinic.Web.Helpers;
using SmartClinic.Web.Models;

namespace SmartClinic.Tests;

public class SlotGeneratorTests
{
    private static readonly DateOnly Today = new DateOnly(2026, 12, 4);
    private static readonly DateOnly Tomorrow = new DateOnly(2026, 12, 5);

    private static DoctorSchedule MakeSchedule(string start, string end, int minutes = 30, int id = 1)
    {
        return new DoctorSchedule
        {
            Id = id,
            StartTime = TimeOnly.Parse(start),
            EndTime = TimeOnly.Parse(end),
            SlotDurationMinutes = minutes,
            Price = 150m,
            ConsultationType = ConsultationType.InClinic
        };
    }

    [Fact]
    public void Generate_FullPeriod_ReturnsAllSlots()
    {
        var schedules = new[] { MakeSchedule("09:00", "11:00") };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Equal(4, result.Count);
        Assert.Equal(new TimeOnly(9, 0), result[0].StartTime);
        Assert.Equal(new TimeOnly(9, 30), result[0].EndTime);
        Assert.Equal(new TimeOnly(10, 30), result[3].StartTime);
        Assert.Equal(new TimeOnly(11, 0), result[3].EndTime);
    }

    [Fact]
    public void Generate_LastSlotMustFitBeforeEnd()
    {
        var schedules = new[] { MakeSchedule("09:00", "10:15") };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Equal(2, result.Count);
        Assert.Equal(new TimeOnly(9, 30), result[1].StartTime);
    }

    [Fact]
    public void Generate_BookedStartTime_IsSkipped()
    {
        var schedules = new[] { MakeSchedule("09:00", "11:00") };
        var booked = new List<TimeOnly> { new TimeOnly(9, 30) };

        var result = SlotGenerator.Generate(schedules, booked, Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Equal(3, result.Count);
        Assert.DoesNotContain(result, s => s.StartTime == new TimeOnly(9, 30));
    }

    [Fact]
    public void Generate_Today_SkipsPastSlots()
    {
        var schedules = new[] { MakeSchedule("09:00", "11:00") };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Today, Today, new TimeOnly(9, 45));

        Assert.Equal(2, result.Count);
        Assert.Equal(new TimeOnly(10, 0), result[0].StartTime);
    }

    [Fact]
    public void Generate_Today_SlotStartingExactlyNowIsSkipped()
    {
        var schedules = new[] { MakeSchedule("09:00", "11:00") };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Today, Today, new TimeOnly(9, 30));

        Assert.Equal(2, result.Count);
        Assert.Equal(new TimeOnly(10, 0), result[0].StartTime);
        Assert.DoesNotContain(result, s => s.StartTime == new TimeOnly(9, 30));
    }

    [Fact]
    public void Generate_FutureDay_IgnoresCurrentTime()
    {
        var schedules = new[] { MakeSchedule("09:00", "10:00") };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(23, 0));

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Generate_TwoSchedules_AreSortedByStartTime()
    {
        var schedules = new[]
        {
            MakeSchedule("14:00", "15:00", 30, 2),
            MakeSchedule("09:00", "10:00", 30, 1)
        };

        var result = SlotGenerator.Generate(schedules, new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Equal(4, result.Count);
        Assert.Equal(new TimeOnly(9, 0), result[0].StartTime);
        Assert.Equal(1, result[0].ScheduleId);
        Assert.Equal(new TimeOnly(14, 30), result[3].StartTime);
        Assert.Equal(2, result[3].ScheduleId);
    }

    [Fact]
    public void Generate_CopiesPriceAndClinicName()
    {
        var schedule = MakeSchedule("09:00", "09:30");
        schedule.Clinic = new Clinic { Name = "Test Clinic" };

        var result = SlotGenerator.Generate(new[] { schedule }, new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Single(result);
        Assert.Equal("Test Clinic", result[0].ClinicName);
        Assert.Equal(150m, result[0].Price);
    }

    [Fact]
    public void Generate_NoSchedules_ReturnsEmpty()
    {
        var result = SlotGenerator.Generate(new List<DoctorSchedule>(), new List<TimeOnly>(), Tomorrow, Today, new TimeOnly(8, 0));

        Assert.Empty(result);
    }
}
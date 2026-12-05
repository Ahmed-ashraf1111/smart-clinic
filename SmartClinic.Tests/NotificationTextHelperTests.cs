using System.Globalization;
using SmartClinic.Web.Helpers;
using SmartClinic.Web.Models;

namespace SmartClinic.Tests;

// Tests change CultureInfo.CurrentUICulture, so they must not run in parallel.
[Collection("Culture")]
public class NotificationTextHelperTests
{
    private static void WithCulture(string culture, Action action)
    {
        CultureInfo original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    [Fact]
    public void JoinParameters_JoinsValuesWithSeparator()
    {
        string result = NotificationTextHelper.JoinParameters("2026-12-05", "10:30");

        Assert.Equal("2026-12-05" + '\u001F' + "10:30", result);
    }

    [Fact]
    public void GetTitle_WithoutTemplateKey_ReturnsStoredTitle()
    {
        var n = new Notification { Title = "Stored title", TemplateKey = null };

        Assert.Equal("Stored title", NotificationTextHelper.GetTitle(n));
    }

    [Fact]
    public void GetMessage_WithEmptyTemplateKey_ReturnsStoredMessage()
    {
        var n = new Notification { Message = "Stored message", TemplateKey = "" };

        Assert.Equal("Stored message", NotificationTextHelper.GetMessage(n));
    }

    [Fact]
    public void GetTitle_UnknownTemplateKey_ReturnsStoredTitle()
    {
        var n = new Notification { Title = "Stored title", TemplateKey = "Notif_DoesNotExist" };

        Assert.Equal("Stored title", NotificationTextHelper.GetTitle(n));
    }

    [Fact]
    public void GetMessage_UnknownTemplateKey_ReturnsStoredMessage()
    {
        var n = new Notification { Message = "Stored message", TemplateKey = "Notif_DoesNotExist" };

        Assert.Equal("Stored message", NotificationTextHelper.GetMessage(n));
    }

    [Fact]
    public void GetTitle_English_ReturnsEnglishTemplate()
    {
        var n = new Notification { Title = "Stored title", TemplateKey = "Notif_NewAppointment" };

        WithCulture("en", () => Assert.Equal("New appointment", NotificationTextHelper.GetTitle(n)));
    }

    [Fact]
    public void GetTitle_Arabic_ReturnsArabicTemplate()
    {
        var n = new Notification { Title = "Stored title", TemplateKey = "Notif_NewAppointment" };

        WithCulture("ar", () => Assert.Equal("\u0645\u0648\u0639\u062F \u062C\u062F\u064A\u062F", NotificationTextHelper.GetTitle(n)));
    }

    [Fact]
    public void GetMessage_English_FormatsParameters()
    {
        var n = new Notification
        {
            Message = "Stored message",
            TemplateKey = "Notif_NewAppointment",
            Parameters = NotificationTextHelper.JoinParameters("2026-12-05", "10:30")
        };

        WithCulture("en", () => Assert.Equal("New booking on 2026-12-05 at 10:30.", NotificationTextHelper.GetMessage(n)));
    }

    [Fact]
    public void GetMessage_Arabic_FormatsParameters()
    {
        var n = new Notification
        {
            Message = "Stored message",
            TemplateKey = "Notif_NewAppointment",
            Parameters = NotificationTextHelper.JoinParameters("2026-12-05", "10:30")
        };

        WithCulture("ar", () =>
        {
            string result = NotificationTextHelper.GetMessage(n);

            Assert.Contains("2026-12-05", result);
            Assert.Contains("10:30", result);
            Assert.DoesNotContain("{0}", result);
            Assert.NotEqual("Stored message", result);
        });
    }

    [Fact]
    public void GetMessage_MissingParameters_ReturnsStoredMessage()
    {
        var n = new Notification
        {
            Message = "Stored message",
            TemplateKey = "Notif_NewAppointment",
            Parameters = null
        };

        WithCulture("en", () => Assert.Equal("Stored message", NotificationTextHelper.GetMessage(n)));
    }
}
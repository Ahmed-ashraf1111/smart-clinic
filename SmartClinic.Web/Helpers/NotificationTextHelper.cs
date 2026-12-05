using SmartClinic.Web.Models;
using SmartClinic.Web.Resources;
using System.Globalization;

namespace SmartClinic.Web.Helpers
{
    public static class NotificationTextHelper
    {
        public const char Separator = '\u001F';

        // Joins the parameter values into one string to store in Notification.Parameters.
        public static string JoinParameters(params string[] values)
        {
            return string.Join(Separator, values);
        }

        public static string GetTitle(Notification n)
        {
            if (string.IsNullOrEmpty(n.TemplateKey))
            {
                return n.Title;
            }

            string? template = SharedResource.ResourceManager.GetString(n.TemplateKey + "Title", CultureInfo.CurrentUICulture);
            return template ?? n.Title;
        }

        public static string GetMessage(Notification n)
        {
            if (string.IsNullOrEmpty(n.TemplateKey))
            {
                return n.Message;
            }

            string? template = SharedResource.ResourceManager.GetString(n.TemplateKey + "Message", CultureInfo.CurrentUICulture);
            if (template == null)
            {
                return n.Message;
            }

            string[] values = string.IsNullOrEmpty(n.Parameters)
                ? Array.Empty<string>()
                : n.Parameters.Split(Separator);

            try
            {
                return string.Format(CultureInfo.CurrentUICulture, template, values);
            }
            catch (FormatException)
            {
                return n.Message;
            }
        }
    }
}
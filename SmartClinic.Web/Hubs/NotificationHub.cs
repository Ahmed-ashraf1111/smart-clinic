using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SmartClinic.Web.Hubs
{
    // Pushes live notifications to the logged in user
    [Authorize]
    public class NotificationHub : Hub
    {
        // Lets a booking page listen to slot changes of one doctor
        public Task JoinDoctor(int doctorId)
        {
            return Groups.AddToGroupAsync(Context.ConnectionId, "doctor-" + doctorId);
        }

        // Stops listening when the patient leaves the page
        public Task LeaveDoctor(int doctorId)
        {
            return Groups.RemoveFromGroupAsync(Context.ConnectionId, "doctor-" + doctorId);
        }
    }
}
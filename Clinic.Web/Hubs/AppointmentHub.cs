using Microsoft.AspNetCore.SignalR;

namespace Clinic.Web.Hubs;

public class AppointmentHub : Hub
{
    public async Task JoinDoctorGroup(int doctorId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"doctor-{doctorId}");
    }

    public async Task LeaveDoctorGroup(int doctorId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"doctor-{doctorId}");
    }
}

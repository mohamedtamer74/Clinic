using Microsoft.AspNetCore.SignalR;

namespace Clinic.Web.Hubs;

[Authorize(Roles = AppRoles.Doctor)]
public class AppointmentHub(IDoctorService doctorService) : Hub
{
    public async Task JoinDoctorGroup(int doctorId)
    {
        var cancellationToken = Context.ConnectionAborted;
        if (!int.TryParse(Context.UserIdentifier, out var userId) ||
            await doctorService.GetDoctorIdByUserIdAsync(userId, cancellationToken) != doctorId)
            throw new HubException("Access denied.");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"doctor-{doctorId}", cancellationToken);
    }

    public async Task LeaveDoctorGroup(int doctorId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"doctor-{doctorId}");
    }
}

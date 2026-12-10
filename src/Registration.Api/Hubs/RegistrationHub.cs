using Microsoft.AspNetCore.SignalR;

namespace Registration.Api.Hubs;

public sealed class RegistrationHub : Hub
{
    public async Task WatchStudent(int studentId)
    {
        if (studentId <= 0)
        {
            throw new HubException("Mã sinh viên không hợp lệ.");
        }

        var groupName = $"student:{studentId}";

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName
        );

        await Clients.Caller.SendAsync(
            "WatchStarted",
            $"Đang theo dõi thông báo của sinh viên {studentId}."
        );
    }
}
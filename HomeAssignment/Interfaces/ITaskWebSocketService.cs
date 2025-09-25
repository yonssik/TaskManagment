using Shared.Models;

namespace TasksAPI.Interfaces
{
    public interface ITaskWebSocketService
    {
        System.Threading.Tasks.Task<WebSocketResponse> SendCommandAsync(string messageType, string taskId, object? data = null);
        System.Threading.Tasks.Task ConnectAsync();
        System.Threading.Tasks.Task DisconnectAsync();
        bool IsConnected { get; }
    }
}

using TasksAPI.Interfaces;

namespace TasksAPI.Services
{
    public class TaskWebSocketHostedService : IHostedService
    {
        private readonly ITaskWebSocketService _webSocketService;
        private readonly ILogger<TaskWebSocketHostedService> _logger;

        public TaskWebSocketHostedService(ITaskWebSocketService webSocketService, ILogger<TaskWebSocketHostedService> logger)
        {
            _webSocketService = webSocketService;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(2000, cancellationToken);
                await _webSocketService.ConnectAsync();
                _logger.LogInformation("TaskWebSocket service started");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not connect to TaskProcessor on startup. Will retry on first request.");
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _webSocketService.DisconnectAsync();
                if (_webSocketService is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                _logger.LogInformation("TaskWebSocket service stopped");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping TaskWebSocket service");
            }
        }
    }
}

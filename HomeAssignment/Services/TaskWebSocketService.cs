using System.Net.WebSockets;
using System.Text;
using TasksAPI.Interfaces;
using Newtonsoft.Json;
using Shared.Models;

namespace TasksAPI.Services
{

    public class TaskWebSocketService : ITaskWebSocketService, IDisposable
    {
        private ClientWebSocket? _webSocket;
        private readonly string _uri;
        private readonly Dictionary<string, TaskCompletionSource<WebSocketResponse>> _pendingRequests;
        private readonly ILogger<TaskWebSocketService> _logger;
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _disposed = false;

        public bool IsConnected => _webSocket?.State == WebSocketState.Open;

        public TaskWebSocketService(IConfiguration configuration, ILogger<TaskWebSocketService> logger)
        {
            _uri = configuration.GetValue<string>("TaskProcessor:WebSocketUrl") ?? "ws://localhost:5001/ws";
            _pendingRequests = new Dictionary<string, TaskCompletionSource<WebSocketResponse>>();
            _logger = logger;
        }

        public async System.Threading.Tasks.Task ConnectAsync()
        {
            if (_webSocket?.State == WebSocketState.Open) return;

            try
            {
                _logger.LogInformation("Attempting to connect to WebSocket at: {Uri}", _uri);
                
                _webSocket?.Dispose();
                
                _webSocket = new ClientWebSocket();
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = new CancellationTokenSource();
                
                await _webSocket.ConnectAsync(new Uri(_uri), _cancellationTokenSource.Token);
                
                _ = System.Threading.Tasks.Task.Run(ListenForResponses);
                
                _logger.LogInformation("Connected to TaskProcessor WebSocket successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to TaskProcessor WebSocket at {Uri}", _uri);
                throw;
            }
        }

        public async Task<WebSocketResponse> SendCommandAsync(string messageType, string taskId, object? data = null)
        {
            _logger.LogInformation("SendCommandAsync called: MessageType={MessageType}, TaskId={TaskId}", messageType, taskId);
            
            if (!IsConnected)
            {
                _logger.LogWarning("WebSocket not connected, attempting to connect...");
                await ConnectAsync();
            }

            if (_webSocket == null)
            {
                throw new InvalidOperationException("WebSocket is not initialized");
            }

            var requestId = Guid.NewGuid().ToString();
            var message = new WebSocketMessage
            {
                MessageType = messageType,
                TaskId = taskId,
                Data = data,
                RequestId = requestId
            };

            var json = JsonConvert.SerializeObject(message);
            var buffer = Encoding.UTF8.GetBytes(json);

            _logger.LogDebug("Sending WebSocket message: {Json}", json);

            var tcs = new TaskCompletionSource<WebSocketResponse>();
            _pendingRequests[requestId] = tcs;

            try
            {
                await _webSocket.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    _cancellationTokenSource?.Token ?? CancellationToken.None);

                _logger.LogDebug("WebSocket message sent successfully, waiting for response...");

                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(
                    timeoutCts.Token, 
                    _cancellationTokenSource?.Token ?? CancellationToken.None);

                var response = await tcs.Task.WaitAsync(combinedCts.Token);
                _logger.LogInformation("Received WebSocket response: Success={Success}", response.Success);
                return response;
            }
            catch (Exception ex)
            {
                _pendingRequests.Remove(requestId);
                _logger.LogError(ex, "Failed to send WebSocket message");
                throw;
            }
        }

        private async System.Threading.Tasks.Task ListenForResponses()
        {
            if (_webSocket == null) return;

            var buffer = new byte[4096];
            var messageBuilder = new StringBuilder();

            try
            {
                while (_webSocket.State == WebSocketState.Open && !(_cancellationTokenSource?.Token.IsCancellationRequested ?? true))
                {
                    var result = await _webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        _cancellationTokenSource?.Token ?? CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var messageChunk = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        messageBuilder.Append(messageChunk);

                        if (result.EndOfMessage)
                        {
                            var fullMessage = messageBuilder.ToString();
                            messageBuilder.Clear();

                            try
                            {
                                var response = JsonConvert.DeserializeObject<WebSocketResponse>(fullMessage);
                                if (response != null && _pendingRequests.TryGetValue(response.RequestId, out var tcs))
                                {
                                    _pendingRequests.Remove(response.RequestId);
                                    tcs.SetResult(response);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Failed to parse WebSocket response: {Message}", fullMessage);
                            }
                        }
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError(ex, "Operation was canceled or aborted");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listening for WebSocket responses");
            }
        }

        public async System.Threading.Tasks.Task DisconnectAsync()
        {
            if (_webSocket?.State == WebSocketState.Open)
            {
                _cancellationTokenSource?.Cancel();
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _webSocket?.Dispose();
                _disposed = true;
            }
        }
    }
}

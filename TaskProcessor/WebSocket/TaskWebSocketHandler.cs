using System.Net.WebSockets;
using System.Text;
using Newtonsoft.Json;
using Shared.Models;
using TaskProcessor.Interfaces;
using TaskProcessor.Services;

namespace TaskProcessor.WebSocket
{
    public class TaskWebSocketHandler
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ITaskAnalyzerClient _taskAnalyzerClient;
        private readonly ILogger<TaskWebSocketHandler> _logger;

        public TaskWebSocketHandler(
            ITaskRepository taskRepository,
            ITaskAnalyzerClient taskAnalyzerClient,
            ILogger<TaskWebSocketHandler> logger)
        {
            _taskRepository = taskRepository;
            _taskAnalyzerClient = taskAnalyzerClient;
            _logger = logger;
        }

        public async System.Threading.Tasks.Task HandleWebSocketAsync(HttpContext context)
        {
            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[4096];
            var messageBuilder = new StringBuilder();

            _logger.LogInformation("WebSocket connection established");

            try
            {
                while (webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var messageChunk = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        messageBuilder.Append(messageChunk);

                        if (result.EndOfMessage)
                        {
                            var fullMessage = messageBuilder.ToString();
                            messageBuilder.Clear();

                            await ProcessMessageAsync(webSocket, fullMessage);
                        }
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                        break;
                    }
                }
            }
            catch (WebSocketException ex)
            {
                _logger.LogError(ex, "WebSocket error occurred");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in WebSocket handler");
            }
            finally
            {
                _logger.LogInformation("WebSocket connection closed");
            }
        }

        private async System.Threading.Tasks.Task ProcessMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                _logger.LogInformation("Received WebSocket message: {Message}", message);
                
                var webSocketMessage = JsonConvert.DeserializeObject<WebSocketMessage>(message);
                if (webSocketMessage == null)
                {
                    _logger.LogError("Failed to deserialize WebSocket message");
                    await SendErrorResponseAsync(webSocket, "", "Invalid message format");
                    return;
                }

                _logger.LogInformation("Processing message type: {MessageType} for task: {TaskId}", 
                    webSocketMessage.MessageType, webSocketMessage.TaskId);

                var response = new WebSocketResponse
                {
                    RequestId = webSocketMessage.RequestId,
                    Success = false
                };

                switch (webSocketMessage.MessageType.ToUpper())
                {
                    case "CREATE_TASK":
                        response = await HandleCreateTaskAsync(webSocketMessage);
                        break;
                    case "UPDATE_TASK_STATUS":
                        response = await HandleUpdateTaskStatusAsync(webSocketMessage);
                        break;
                    case "DELETE_TASK":
                        response = await HandleDeleteTaskAsync(webSocketMessage);
                        break;
                    case "GET_TASK":
                        response = await HandleGetTaskAsync(webSocketMessage);
                        break;
                    case "GET_ALL_TASKS":
                        response = await HandleGetAllTasksAsync(webSocketMessage);
                        break;
                    default:
                        response.ErrorMessage = $"Unknown message type: {webSocketMessage.MessageType}";
                        break;
                }

                await SendResponseAsync(webSocket, response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing WebSocket message: {Message}", message);
                await SendErrorResponseAsync(webSocket, "", "Internal server error");
            }
        }

        private async Task<WebSocketResponse> HandleCreateTaskAsync(WebSocketMessage message)
        {
            try
            {
                var requestJson = message.Data?.ToString();
                if (string.IsNullOrEmpty(requestJson))
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Missing task data"
                    };
                }

                var createRequest = JsonConvert.DeserializeObject<CreateTaskRequest>(requestJson);
                if (createRequest == null)
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Invalid task data format"
                    };
                }

                var task = await _taskRepository.CreateTaskAsync(createRequest);
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = true,
                    Data = task
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating task");
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = false,
                    ErrorMessage = "Failed to create task"
                };
            }
        }

        private async Task<WebSocketResponse> HandleUpdateTaskStatusAsync(WebSocketMessage message)
        {
            try
            {
                var requestJson = message.Data?.ToString();
                if (string.IsNullOrEmpty(requestJson))
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Missing status update data"
                    };
                }

                var updateRequest = JsonConvert.DeserializeObject<UpdateTaskStatusRequest>(requestJson);
                if (updateRequest == null)
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Invalid status update data format"
                    };
                }

                var task = await _taskRepository.UpdateTaskStatusAsync(message.TaskId, updateRequest.IsActive);
                if (task == null)
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Task not found"
                    };
                }

                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = true,
                    Data = task
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating task status for ID: {TaskId}", message.TaskId);
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = false,
                    ErrorMessage = "Failed to update task status"
                };
            }
        }

        private async Task<WebSocketResponse> HandleDeleteTaskAsync(WebSocketMessage message)
        {
            try
            {
                var success = await _taskRepository.DeleteTaskAsync(message.TaskId);
                if (!success)
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Task not found"
                    };
                }

                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting task with ID: {TaskId}", message.TaskId);
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = false,
                    ErrorMessage = "Failed to delete task"
                };
            }
        }

        private async Task<WebSocketResponse> HandleGetTaskAsync(WebSocketMessage message)
        {
            try
            {
                var task = await _taskRepository.GetTaskAsync(message.TaskId);
                if (task == null)
                {
                    return new WebSocketResponse
                    {
                        RequestId = message.RequestId,
                        Success = false,
                        ErrorMessage = "Task not found"
                    };
                }

                var analysis = await _taskAnalyzerClient.AnalyzeTaskAsync(message.TaskId);
                var taskWithAnalysis = new TaskWithAnalysisResponse
                {
                    Task = task,
                    Analysis = analysis
                };

                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = true,
                    Data = taskWithAnalysis
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting task with ID: {TaskId}", message.TaskId);
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = false,
                    ErrorMessage = "Failed to get task"
                };
            }
        }

        private async Task<WebSocketResponse> HandleGetAllTasksAsync(WebSocketMessage message)
        {
            try
            {
                var tasks = await _taskRepository.GetAllTasksAsync();
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = true,
                    Data = tasks
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all tasks");
                return new WebSocketResponse
                {
                    RequestId = message.RequestId,
                    Success = false,
                    ErrorMessage = "Failed to get tasks"
                };
            }
        }

        private async System.Threading.Tasks.Task SendResponseAsync(System.Net.WebSockets.WebSocket webSocket, WebSocketResponse response)
        {
            try
            {
                var json = JsonConvert.SerializeObject(response);
                var buffer = Encoding.UTF8.GetBytes(json);
                
                await webSocket.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending WebSocket response");
            }
        }

        private async System.Threading.Tasks.Task SendErrorResponseAsync(System.Net.WebSockets.WebSocket webSocket, string requestId, string errorMessage)
        {
            var response = new WebSocketResponse
            {
                RequestId = requestId,
                Success = false,
                ErrorMessage = errorMessage
            };

            await SendResponseAsync(webSocket, response);
        }
    }
}

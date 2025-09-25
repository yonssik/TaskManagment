using System.ComponentModel.DataAnnotations;

namespace Shared.Models
{
    public class Task
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string? ParentId { get; set; }
        public List<string> ChildrenIds { get; set; } = new List<string>();
        public bool IsActive { get; set; } = true;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
        public DateTime? DateUpdated { get; set; }
    }

    public class CreateTaskRequest
    {
        [Required]
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ParentId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateTaskStatusRequest
    {
        [Required]
        public bool IsActive { get; set; }
    }

    public class WebSocketMessage
    {
        public string MessageType { get; set; } = string.Empty;
        public string TaskId { get; set; } = string.Empty;
        public object? Data { get; set; }
        public string RequestId { get; set; } = Guid.NewGuid().ToString();
    }

    public class WebSocketResponse
    {
        public string RequestId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public object? Data { get; set; }
    }

    public class TaskAnalysisResult
    {
        public string TaskId { get; set; } = string.Empty;
        public int MaxTreeLevel { get; set; }
        public string FormattedResult { get; set; } = string.Empty;
    }

    public class TaskWithAnalysisResponse
    {
        public Task Task { get; set; } = new Task();
        public TaskAnalysisResult Analysis { get; set; } = new TaskAnalysisResult();
    }
}

using System.Collections.Concurrent;
using TaskProcessor.Interfaces;

namespace TaskProcessor.Services
{
    public class InMemoryTaskRepository : ITaskRepository
    {
        private readonly ConcurrentDictionary<string, Shared.Models.Task> _tasks = new();
        private readonly ILogger<InMemoryTaskRepository> _logger;

        public InMemoryTaskRepository(ILogger<InMemoryTaskRepository> logger)
        {
            _logger = logger;
        }

        public System.Threading.Tasks.Task<Shared.Models.Task> CreateTaskAsync(Shared.Models.CreateTaskRequest request)
        {
            var task = new Shared.Models.Task
            {
                Id = Guid.NewGuid().ToString(),
                Title = request.Title,
                Description = request.Description,
                ParentId = request.ParentId,
                IsActive = request.IsActive,
                DateCreated = DateTime.UtcNow,
                DateUpdated = DateTime.UtcNow
            };

            if (!string.IsNullOrEmpty(request.ParentId) && _tasks.TryGetValue(request.ParentId, out var parentTask))
            {
                parentTask.ChildrenIds.Add(task.Id);
                parentTask.DateUpdated = DateTime.UtcNow;
            }

            _tasks[task.Id] = task;
            _logger.LogInformation("Created task {TaskId} with title '{Title}'", task.Id, task.Title);
            
            return System.Threading.Tasks.Task.FromResult(task);
        }

        public System.Threading.Tasks.Task<Shared.Models.Task?> GetTaskAsync(string id)
        {
            _tasks.TryGetValue(id, out var task);

            return System.Threading.Tasks.Task.FromResult(task);
        }

        public System.Threading.Tasks.Task<IEnumerable<Shared.Models.Task>> GetAllTasksAsync()
        {
            return System.Threading.Tasks.Task.FromResult(_tasks.Values.AsEnumerable());
        }

        public System.Threading.Tasks.Task<Shared.Models.Task?> UpdateTaskStatusAsync(string id, bool isActive)
        {
            if (_tasks.TryGetValue(id, out var task))
            {
                task.IsActive = isActive;
                task.DateUpdated = DateTime.UtcNow;
                _logger.LogInformation("Updated task {TaskId} status to {IsActive}", id, isActive);

                return System.Threading.Tasks.Task.FromResult<Shared.Models.Task?>(task);
            }

            return System.Threading.Tasks.Task.FromResult<Shared.Models.Task?>(null);
        }

        public System.Threading.Tasks.Task<bool> DeleteTaskAsync(string id)
        {
            if (_tasks.TryGetValue(id, out var task))
            {
                if (!string.IsNullOrEmpty(task.ParentId) && _tasks.TryGetValue(task.ParentId, out var parentTask))
                {
                    parentTask.ChildrenIds.Remove(id);
                    parentTask.DateUpdated = DateTime.UtcNow;
                }

                foreach (var childId in task.ChildrenIds)
                {
                    if (_tasks.TryGetValue(childId, out var childTask))
                    {
                        childTask.ParentId = null;
                        childTask.DateUpdated = DateTime.UtcNow;
                    }
                }

                _tasks.TryRemove(id, out _);
                _logger.LogInformation("Deleted task {TaskId}", id);

                return System.Threading.Tasks.Task.FromResult(true);
            }

            return System.Threading.Tasks.Task.FromResult(false);
        }

        public System.Threading.Tasks.Task<IEnumerable<Shared.Models.Task>> GetTaskHierarchyAsync(string taskId)
        {
            var hierarchy = new List<Shared.Models.Task>();
            var visited = new HashSet<string>();

            void TraverseHierarchy(string id)
            {
                if (visited.Contains(id) || !_tasks.TryGetValue(id, out var task))
                    return;

                visited.Add(id);
                hierarchy.Add(task);

                if (!string.IsNullOrEmpty(task.ParentId))
                {
                    TraverseHierarchy(task.ParentId);
                }
                foreach (var childId in task.ChildrenIds)
                {
                    TraverseHierarchy(childId);
                }
            }

            TraverseHierarchy(taskId);
            return System.Threading.Tasks.Task.FromResult(hierarchy.AsEnumerable());
        }
    }
}

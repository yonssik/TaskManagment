namespace TaskProcessor.Interfaces
{ 
    public interface ITaskRepository
    {
        System.Threading.Tasks.Task<Shared.Models.Task> CreateTaskAsync(Shared.Models.CreateTaskRequest request);
        System.Threading.Tasks.Task<Shared.Models.Task?> GetTaskAsync(string id);
        System.Threading.Tasks.Task<IEnumerable<Shared.Models.Task>> GetAllTasksAsync();
        System.Threading.Tasks.Task<Shared.Models.Task?> UpdateTaskStatusAsync(string id, bool isActive);
        System.Threading.Tasks.Task<bool> DeleteTaskAsync(string id);
        System.Threading.Tasks.Task<IEnumerable<Shared.Models.Task>> GetTaskHierarchyAsync(string taskId);
    }
}

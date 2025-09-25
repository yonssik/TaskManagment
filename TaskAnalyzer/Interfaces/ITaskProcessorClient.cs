using TaskModel = Shared.Models.Task;

namespace TaskAnalyzer.Interfaces
{
    public interface ITaskProcessorClient
    {
        System.Threading.Tasks.Task<IEnumerable<TaskModel>?> GetTaskHierarchyAsync(string taskId);
    }
}

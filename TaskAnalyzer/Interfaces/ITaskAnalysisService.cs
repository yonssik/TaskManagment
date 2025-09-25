using Shared.Models;
using TaskModel = Shared.Models.Task;

namespace TaskAnalyzer.Interfaces
{
    public interface ITaskAnalysisService
    {
        System.Threading.Tasks.Task<TaskAnalysisResult> AnalyzeTaskAsync(string taskId);
        int CalculateMaxTreeLevel(IEnumerable<TaskModel> hierarchy, string rootTaskId);
    }
}

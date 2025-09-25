using Shared.Models;
using TaskAnalyzer.Interfaces;
using TaskModel = Shared.Models.Task;

namespace TaskAnalyzer.Services
{
    public class TaskAnalysisService : ITaskAnalysisService
    {
        private readonly ITaskProcessorClient _taskProcessorClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TaskAnalysisService> _logger;

        public TaskAnalysisService(
            ITaskProcessorClient taskProcessorClient,
            IConfiguration configuration,
            ILogger<TaskAnalysisService> logger)
        {
            _taskProcessorClient = taskProcessorClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async System.Threading.Tasks.Task<TaskAnalysisResult> AnalyzeTaskAsync(string taskId)
        {
            try
            {
                var hierarchy = await _taskProcessorClient.GetTaskHierarchyAsync(taskId) ?? [];

                if (!hierarchy.Any())
                {
                    _logger.LogWarning("No hierarchy data returned for task {TaskId}. Returning level 0.", taskId);
                }

                var maxLevel = CalculateMaxTreeLevel(hierarchy, taskId);
                var template = _configuration.GetValue<string>("Analysis:Template") ?? 
                               "The maximum tree level for this task is {level}.";
                
                var formattedResult = template.Replace("{level}", maxLevel.ToString());

                var result = new TaskAnalysisResult
                {
                    TaskId = taskId,
                    MaxTreeLevel = maxLevel,
                    FormattedResult = formattedResult
                };

                _logger.LogInformation("Analyzed task {TaskId} with max tree level {MaxLevel}", taskId, maxLevel);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing task {TaskId}", taskId);
                throw;
            }
        }

        public int CalculateMaxTreeLevel(IEnumerable<TaskModel> hierarchy, string rootTaskId)
        {
            var tasks = hierarchy.ToList();
            var taskDict = tasks.ToDictionary(t => t.Id, t => t);

            if (!taskDict.ContainsKey(rootTaskId))
            {
                return 0;
            }

            return CalculateDepth(taskDict, rootTaskId, new HashSet<string>());
        }

        private int CalculateDepth(Dictionary<string, TaskModel> taskDict, string taskId, HashSet<string> visited)
        {
            if (visited.Contains(taskId) || !taskDict.ContainsKey(taskId))
            {
                return 0;
            }

            visited.Add(taskId);
            var task = taskDict[taskId];
            
            if (task.ChildrenIds == null || !task.ChildrenIds.Any())
            {
                visited.Remove(taskId);
                return 1;
            }

            var maxChildDepth = 0;
            foreach (var childId in task.ChildrenIds)
            {
                var childDepth = CalculateDepth(taskDict, childId, visited);
                maxChildDepth = Math.Max(maxChildDepth, childDepth);
            }

            visited.Remove(taskId);
            return 1 + maxChildDepth;
        }

    }
}

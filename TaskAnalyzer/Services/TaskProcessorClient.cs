using TaskAnalyzer.Interfaces;
using TaskModel = Shared.Models.Task;

namespace TaskAnalyzer.Services
{
    public class TaskProcessorClient : ITaskProcessorClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TaskProcessorClient> _logger;
        private readonly string _baseUrl;

        public TaskProcessorClient(HttpClient httpClient, IConfiguration configuration, ILogger<TaskProcessorClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _baseUrl = configuration.GetValue<string>("TaskProcessor:BaseUrl") ?? "http://localhost:5001";
        }

        public async System.Threading.Tasks.Task<IEnumerable<TaskModel>?> GetTaskHierarchyAsync(string taskId)
        {
            try
            {
                var url = $"{_baseUrl}/api/tasks/{taskId}/hierarchy";
                _logger.LogDebug("Calling TaskProcessor at {Url}", url);

                var response = await _httpClient.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var tasks = Newtonsoft.Json.JsonConvert.DeserializeObject<IEnumerable<TaskModel>>(content);
                    _logger.LogInformation("Successfully retrieved hierarchy for task {TaskId}", taskId);
                    return tasks;
                }
                else
                {
                    _logger.LogWarning("TaskProcessor returned {StatusCode} for task {TaskId}", response.StatusCode, taskId);
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error calling TaskProcessor for task {TaskId}", taskId);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting hierarchy for task {TaskId}", taskId);
                return null;
            }
        }
    }
}

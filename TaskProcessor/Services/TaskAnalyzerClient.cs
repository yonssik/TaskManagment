using Shared.Models;

namespace TaskProcessor.Services
{
    public interface ITaskAnalyzerClient
    {
        System.Threading.Tasks.Task<TaskAnalysisResult?> AnalyzeTaskAsync(string taskId);
    }

    public class TaskAnalyzerClient : ITaskAnalyzerClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TaskAnalyzerClient> _logger;
        private readonly string _baseUrl;

        public TaskAnalyzerClient(HttpClient httpClient, IConfiguration configuration, ILogger<TaskAnalyzerClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _baseUrl = configuration.GetValue<string>("TaskAnalyzer:BaseUrl") ?? "http://localhost:5002";
        }

        public async System.Threading.Tasks.Task<TaskAnalysisResult?> AnalyzeTaskAsync(string taskId)
        {
            try
            {
                var url = $"{_baseUrl}/api/TaskAnalyzer/analyze-task/{taskId}";
                _logger.LogDebug("Calling TaskAnalyzer at {Url}", url);

                var response = await _httpClient.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var result = Newtonsoft.Json.JsonConvert.DeserializeObject<TaskAnalysisResult>(content);
                    _logger.LogInformation("Successfully analyzed task {TaskId}", taskId);
                    return result;
                }
                else
                {
                    _logger.LogWarning("TaskAnalyzer returned {StatusCode} for task {TaskId}", response.StatusCode, taskId);
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP error calling TaskAnalyzer for task {TaskId}", taskId);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing task {TaskId}", taskId);
                return null;
            }
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using TaskAnalyzer.Services;
using Shared.Models;
using TaskAnalyzer.Interfaces;

namespace TaskAnalyzer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class TaskAnalyzerController : ControllerBase
    {
        private readonly ITaskAnalysisService _analysisService;
        private readonly ILogger<TaskAnalyzerController> _logger;

        public TaskAnalyzerController(ITaskAnalysisService analysisService, ILogger<TaskAnalyzerController> logger)
        {
            _analysisService = analysisService;
            _logger = logger;
        }

        /// <summary>
        /// Analyze a task and calculate its maximum tree level
        /// </summary>
        /// <param name="id">Task ID to analyze</param>
        /// <returns>Task analysis result with formatted string</returns>
        [HttpGet("analyze-task/{id}")]
        [ProducesResponseType(typeof(TaskAnalysisResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AnalyzeTask(string id)
        {
            try
            {
                _logger.LogInformation("Analyzing task with ID: {TaskId}", id);
                
                var result = await _analysisService.AnalyzeTaskAsync(id);
                
                if (result == null)
                {
                    return NotFound($"Task with ID {id} not found or could not be analyzed");
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error analyzing task with ID: {TaskId}", id);
                return StatusCode(500, "Internal server error while analyzing task");
            }
        }

        /// <summary>
        /// Get service health status
        /// </summary>
        /// <returns>Service status</returns>
        [HttpGet("health")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult Health()
        {
            return Ok(new { 
                Service = "TaskAnalyzer",
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Version = "1.0.0"
            });
        }
    }
}

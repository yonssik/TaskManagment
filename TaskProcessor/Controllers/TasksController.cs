using Microsoft.AspNetCore.Mvc;
using TaskProcessor.Interfaces;
using TaskModel = Shared.Models.Task;

namespace TaskProcessor.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ILogger<TasksController> _logger;

        public TasksController(ITaskRepository taskRepository, ILogger<TasksController> logger)
        {
            _taskRepository = taskRepository;
            _logger = logger;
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
                Service = "TaskProcessor",
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Version = "1.0.0"
            });
        }

        /// <summary>
        /// Get task hierarchy for analysis
        /// </summary>
        /// <param name="id">Task ID</param>
        /// <returns>Task hierarchy</returns>
        [HttpGet("{id}/hierarchy")]
        [ProducesResponseType(typeof(IEnumerable<TaskModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetTaskHierarchy(string id)
        {
            try
            {
                var task = await _taskRepository.GetTaskAsync(id);
                if (task == null)
                {
                    return NotFound($"Task with ID {id} not found");
                }

                var hierarchy = await _taskRepository.GetTaskHierarchyAsync(id);
                return Ok(hierarchy);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting task hierarchy for ID: {TaskId}", id);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Shared.Models;
using TasksAPI.Interfaces;
using Newtonsoft.Json;

namespace TasksAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class TasksController : ControllerBase
    {
        private readonly ITaskWebSocketService _webSocketService;
        private readonly ILogger<TasksController> _logger;

        public TasksController(ITaskWebSocketService webSocketService, ILogger<TasksController> logger)
        {
            _webSocketService = webSocketService;
            _logger = logger;
        }

        /// <summary>
        /// Create a new task
        /// </summary>
        /// <param name="request">Task creation request</param>
        /// <returns>Created task</returns>
        [HttpPost]
        [ProducesResponseType(typeof(Shared.Models.Task), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var response = await _webSocketService.SendCommandAsync("CREATE_TASK", "", request);
                
                if (response.Success && response.Data != null)
                {
                    var taskData = JsonConvert.DeserializeObject<Shared.Models.Task>(response.Data.ToString()!);
                    return CreatedAtAction(nameof(CreateTask), taskData);
                }
                
                return StatusCode(500, response.ErrorMessage ?? "Failed to create task");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating task");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update task status (activate/deactivate)
        /// </summary>
        /// <param name="id">Task ID</param>
        /// <param name="request">Status update request</param>
        /// <returns>Updated task</returns>
        [HttpPut("{id}/status")]
        [ProducesResponseType(typeof(Shared.Models.Task), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateTaskStatus(string id, [FromBody] UpdateTaskStatusRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var response = await _webSocketService.SendCommandAsync("UPDATE_TASK_STATUS", id, request);
                
                if (response.Success && response.Data != null)
                {
                    var taskData = JsonConvert.DeserializeObject<Shared.Models.Task>(response.Data.ToString()!);
                    return Ok(taskData);
                }
                
                if (response.ErrorMessage?.Contains("not found") == true)
                {
                    return NotFound($"Task with ID {id} not found");
                }
                
                return StatusCode(500, response.ErrorMessage ?? "Failed to update task status");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating task status for ID: {TaskId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete a task
        /// </summary>
        /// <param name="id">Task ID</param>
        /// <returns>No content if successful</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteTask(string id)
        {
            try
            {
                var response = await _webSocketService.SendCommandAsync("DELETE_TASK", id);
                
                if (response.Success)
                {
                    return NoContent();
                }
                
                if (response.ErrorMessage?.Contains("not found") == true)
                {
                    return NotFound($"Task with ID {id} not found");
                }
                
                return StatusCode(500, response.ErrorMessage ?? "Failed to delete task");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting task with ID: {TaskId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get task details (optional endpoint for testing)
        /// </summary>
        /// <param name="id">Task ID</param>
        /// <returns>Task details</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(Shared.Models.Task), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetTask(string id)
        {
            try
            {
                var response = await _webSocketService.SendCommandAsync("GET_TASK", id);
                
                if (response.Success && response.Data != null)
                {
                    var taskWithAnalysis = JsonConvert.DeserializeObject<TaskWithAnalysisResponse>(response.Data.ToString()!);
                    return Ok(taskWithAnalysis);
                }
                
                if (response.ErrorMessage?.Contains("not found") == true)
                {
                    return NotFound($"Task with ID {id} not found");
                }
                
                return StatusCode(500, response.ErrorMessage ?? "Failed to get task");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting task with ID: {TaskId}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get all tasks (optional endpoint for testing)
        /// </summary>
        /// <returns>List of all tasks</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<Shared.Models.Task>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllTasks()
        {
            try
            {
                var response = await _webSocketService.SendCommandAsync("GET_ALL_TASKS", "");
                
                if (response.Success && response.Data != null)
                {
                    var tasksData = JsonConvert.DeserializeObject<IEnumerable<Shared.Models.Task>>(response.Data.ToString()!);
                    return Ok(tasksData);
                }
                
                return StatusCode(500, response.ErrorMessage ?? "Failed to get tasks");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all tasks");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}

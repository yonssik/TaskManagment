# Task Management System - Multi-Service Backend

A demonstration of a multi-service backend system for managing hierarchical tasks, showcasing REST APIs, WebSocket communication, database interactions, and service-to-service communication.

## 🏗️ System Architecture

The system consists of three distinct microservices:

```
┌─────────────────┐    WebSocket     ┌─────────────────┐    HTTP      ┌─────────────────┐
│   Service 1     │─────────────────▶│   Service 2     │─────────────▶│   Service 3     │
│  API Gateway    │                  │ Task Processor  │              │ Task Analyzer   │
│ (TaskManager)   │                  │                 │              │                 │
│                 │                  │                 │              │                 │
│ - REST API      │                  │ - WebSocket     │              │ - Analysis API  │
│ - Swagger Docs  │                  │ - In-Memory DB  │              │ - Tree Level    │
│                 │                  │ - CRUD Ops      │              │   Calculation   │
└─────────────────┘                  └─────────────────┘              └─────────────────┘
  Port 5000                            Port 5001                        Port 5002
```

## 🚀 Services Overview

### Service 1: API Gateway (TaskManager)
- **Purpose**: Public-facing REST API for task management
- **Port**: 5000
- **Technology**: ASP.NET Core Web API with Swagger/OpenAPI
- **Communication**: WebSocket client to Service 2
- **Key Features**:
  - Complete Swagger/OpenAPI documentation
  - CORS enabled for web client access
  - WebSocket connection management with retry logic
  - Comprehensive error handling and logging

**Endpoints:**
- `POST /api/tasks` - Create a new task
- `PUT /api/tasks/{id}/status` - Update task status (activate/deactivate)
- `DELETE /api/tasks/{id}` - Delete a task
- `GET /api/tasks/{id}` - Get task details (includes analysis)
- `GET /api/tasks` - Get all tasks

### Service 2: Task Handler (TaskProcessor)
- **Purpose**: WebSocket server handling all database operations
- **Port**: 5001
- **Technology**: ASP.NET Core with WebSocket support
- **Database**: In-memory concurrent dictionary (thread-safe)
- **Communication**: 
  - WebSocket server for Service 1
  - HTTP client to Service 3

**Key Features:**
- WebSocket message handling with request/response correlation
- Complete CRUD operations for tasks
- Parent-child relationship management
- Task hierarchy retrieval for analysis
- Automatic cleanup of relationships on deletion
- Health endpoint (`GET /api/tasks/health`)

### Service 3: Task Analyzer
- **Purpose**: Analyzes task hierarchies and calculates tree depth
- **Port**: 5002
- **Technology**: ASP.NET Core Web API
- **Communication**: HTTP server for Service 2

**Key Features:**
- Maximum tree level calculation algorithm
- Configurable response templates
- Cycle detection in task hierarchies
  (cycle avoidance via visited set)

**Endpoints:**
- `GET /api/TaskAnalyzer/analyze-task/{id}` - Analyze task and return formatted result
- `GET /api/TaskAnalyzer/health` - Service health check

## 🎯 Task Model

```csharp
public class Task
{
    public string Id { get; set; }                  // Unique identifier
    public string? ParentId { get; set; }           // Parent task ID
    public List<string> ChildrenIds { get; set; }   // Child task IDs
    public bool IsActive { get; set; }              // Active/inactive status
    public string Title { get; set; }               // Task title
    public string Description { get; set; }         // Task description
    public DateTime DateCreated { get; set; }       // Creation timestamp
    public DateTime? DateUpdated { get; set; }      // Last update timestamp
}
```

## 🔧 Technology Stack

### Framework & Runtime
- **.NET 8.0** - Latest LTS version for all services
- **ASP.NET Core** - Web framework for APIs and WebSocket support

### Communication Protocols
- **REST API** - Service 1 public interface
- **WebSocket** - Real-time communication between Services 1 & 2
- **HTTP** - Service 2 to Service 3 communication

### Data Storage
- **In-Memory Database** - ConcurrentDictionary for thread-safe operations
- **Thread-Safe Operations** - All CRUD operations are atomic

### Documentation & Testing
- **Swagger/OpenAPI 3.0** - Comprehensive API documentation
- **XML Documentation** - Inline API documentation

### Libraries & Packages
- **Newtonsoft.Json** - JSON serialization for WebSocket messages
- **Swashbuckle.AspNetCore** - Swagger UI generation
- **System.Net.WebSockets.Client** - WebSocket client implementation

## 🚀 Quick Start Guide

### Prerequisites
- .NET 8.0 SDK or later
- Visual Studio 2022 or VS Code
- PowerShell (Windows)

### 1. Clone and Setup
```powershell
# Clone the repository (if from GitHub)
git clone <repository-url>
cd HomeAssignment

# Or navigate to your project directory
cd c:\Dev\VSStudio2022\HomeAssignment
```

### 2. Build the Solution
```powershell
# Build all projects
dotnet build HomeAssignment.sln

# Or build individually
dotnet build HomeAssignment\HomeAssignment.csproj
dotnet build TaskProcessor\TaskProcessor.csproj
dotnet build TaskAnalyzer\TaskAnalyzer.csproj
```

### 3. Run the Services

**Option A: Using Visual Studio**
1. Open `HomeAssignment.sln` in Visual Studio 2022
2. Set multiple startup projects:
   - Right-click solution → Properties → Multiple startup projects
   - Set all three projects to "Start"
3. Press F5 to run all services

**Option B: Using Command Line**
Open three separate PowerShell terminals:

```powershell
# Terminal 1: Task Analyzer (Service 3) - Start first
cd TaskAnalyzer
dotnet run

# Terminal 2: Task Processor (Service 2) - Start second
cd TaskProcessor
dotnet run

# Terminal 3: API Gateway (Service 1) - Start last
cd HomeAssignment
dotnet run
```

### 4. Access the Services

- **API Gateway (Swagger)**: http://localhost:5000
- **Task Processor Health**: http://localhost:5001/api/tasks/health
- **Task Analyzer (Swagger)**: http://localhost:5002/swagger

## 📖 API Documentation

### Swagger/OpenAPI Access
- **Primary API Documentation**: http://localhost:5000
- **Task Analyzer Documentation**: http://localhost:5002/swagger

### Example API Calls

#### Create a Task
```http
POST http://localhost:5000/api/tasks
Content-Type: application/json

{
  "title": "Main Project",
  "description": "Top-level project task",
  "isActive": true
}
```

#### Create a Child Task
```http
POST http://localhost:5000/api/tasks
Content-Type: application/json

{
  "title": "Sub-task",
  "description": "Child task",
  "parentId": "{parent-task-id}",
  "isActive": true
}
```

#### Update Task Status
```http
PUT http://localhost:5000/api/tasks/{task-id}/status
Content-Type: application/json

{
  "isActive": false
}
```

#### Delete Task
```http
DELETE http://localhost:5000/api/tasks/{task-id}
```

#### Get Task with Analysis
```http
GET http://localhost:5000/api/tasks/{task-id}
```

## 🧪 Testing the System

### Sample Test Scenario

1. **Create a task hierarchy:**
   ```
   Task A (root)
   └── Task B (child of A)
       └── Task C (child of B)
           └── Task D (child of C)
   ```

2. **Test the analysis:**
   - Call `GET /api/tasks/{task-a-id}`
   - Should return: "The maximum tree level for this task is 4."

3. **Test status updates:**
   - Update Task B to inactive
   - Verify the change persists

4. **Test deletion:**
   - Delete Task B
   - Verify Task C's parent is now null
   - Verify Task A no longer lists B as a child

### Creating Test Data
Create tasks manually using the API to form hierarchies (see sample scenario above). There is no pre-seeded data; all tasks exist only in memory for the current run.

## 🔧 Configuration

### Service Ports
- Service 1 (API Gateway): 5000
- Service 2 (Task Processor): 5001
- Service 3 (Task Analyzer): 5002

### WebSocket Configuration
```json
{
  "TaskProcessor": {
    "WebSocketUrl": "ws://localhost:5001/ws"
  }
}
```

### Analysis Template Configuration
```json
{
  "Analysis": {
    "Template": "The maximum tree level for this task is {level}."
  }
}
```

## 🎯 Design Decisions

### Architecture Choices

1. **Microservices Pattern**: Each service has a single responsibility
2. **WebSocket for Real-time Communication**: Enables efficient bidirectional communication between Services 1 & 2
3. **HTTP for Analysis Requests**: Simple request/response pattern for Service 3
4. **In-Memory Database**: Fast access, suitable for demonstration purposes
5. **Shared Models**: Common data structures reduce coupling while maintaining consistency

### Communication Patterns

1. **Service 1 → Service 2**: WebSocket with request/response correlation
2. **Service 2 → Service 3**: HTTP REST calls for analysis
3. **Error Handling**: Comprehensive error handling at all service boundaries
4. **Async/Await**: All I/O operations are asynchronous for better performance

### Data Management

1. **Thread-Safe Operations**: ConcurrentDictionary ensures safe concurrent access
2. **Relationship Integrity**: Automatic cleanup of parent-child relationships
3. **Hierarchical Structure**: Proper bidirectional parent-child references
4. **Immutable IDs**: GUIDs prevent ID conflicts

## 🚦 Service Health Monitoring

Health endpoints:

- **TaskProcessor**: `GET http://localhost:5001/api/tasks/health`
- **TaskAnalyzer**: `GET http://localhost:5002/api/TaskAnalyzer/health`

## 🔍 Troubleshooting

### Common Issues

1. **WebSocket Connection Failed**:
   - Ensure TaskProcessor (Service 2) is running on port 5001
   - Check firewall settings
   - Verify WebSocket URL in configuration

2. **Service Not Starting**:
   - Check if ports 5000, 5001, 5002 are available
   - Verify .NET 8.0 SDK is installed
   - Check for compilation errors

3. **Task Analysis Fails**:
   - Ensure TaskAnalyzer (Service 3) is running on port 5002
   - Check network connectivity between services
   - Verify task exists in TaskProcessor

### Logs and Debugging

All services include comprehensive logging:
- Set `"LogLevel"` to `"Debug"` in `appsettings.Development.json`
- Check console output for detailed operation logs
- WebSocket message flow is logged for debugging

## 🎯 Features Implemented

✅ **All Required Features**:
- REST API with Swagger documentation
- WebSocket communication between Services 1 & 2
- HTTP communication between Services 2 & 3
- Complete CRUD operations for tasks
- Parent-child task relationships
- Task hierarchy analysis
- Maximum tree level calculation
- Configurable response templates
- Comprehensive error handling
- Service health monitoring

✅ **Additional Features**:
- Thread-safe in-memory database
- Comprehensive API documentation
- CORS support for web clients
- Detailed logging and debugging
- Graceful service degradation
- Request/response correlation for WebSocket messages

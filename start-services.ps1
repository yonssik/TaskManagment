# PowerShell script to start all services
Write-Host "Starting Task Management System Services..." -ForegroundColor Green

# Function to start a service in a new window
function Start-Service {
    param(
        [string]$ServiceName,
        [string]$ProjectPath,
        [int]$Port
    )
    
    Write-Host "Starting $ServiceName on port $Port..." -ForegroundColor Yellow
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$ProjectPath'; dotnet run"
    Start-Sleep -Seconds 2
}

# Start services in order (dependencies first)
Start-Service "Task Analyzer (Service 3)" "TaskAnalyzer" 5002
Start-Sleep -Seconds 3

Start-Service "Task Processor (Service 2)" "TaskProcessor" 5001
Start-Sleep -Seconds 3

Start-Service "API Gateway (Service 1)" "HomeAssignment" 5000

Write-Host "`nAll services are starting up..." -ForegroundColor Green
Write-Host "Wait a few seconds, then access:" -ForegroundColor Cyan
Write-Host "- API Gateway (Swagger): http://localhost:5000" -ForegroundColor White
Write-Host "- Task Analyzer (Swagger): http://localhost:5002/swagger" -ForegroundColor White
Write-Host "- Task Processor Health: http://localhost:5001/api/tasks/health" -ForegroundColor White

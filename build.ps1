# PowerShell script to build all services
Write-Host "Building Task Management System..." -ForegroundColor Green

# Build the entire solution
Write-Host "Building solution..." -ForegroundColor Yellow
dotnet build HomeAssignment.sln

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nBuild completed successfully!" -ForegroundColor Green
    Write-Host "You can now run the services using:" -ForegroundColor Cyan
    Write-Host "  .\start-services.ps1" -ForegroundColor White
} else {
    Write-Host "`nBuild failed. Please check the errors above." -ForegroundColor Red
}

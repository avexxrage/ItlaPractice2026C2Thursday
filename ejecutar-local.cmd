@echo off
REM Ejecuta el API y la app web en modo desarrollo (datos de demostracion) en http://localhost:5180
set ASPNETCORE_ENVIRONMENT=Development
cd /d "%~dp0src\VehicleRental.API"
dotnet run --no-launch-profile --urls http://localhost:5180
pause

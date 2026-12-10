@echo off
rem Inicia la API (.NET) y el frontend (Angular) en dos ventanas.
cd /d "%~dp0"
start "API - Gestor de Videojuegos" cmd /k "cd src && dotnet run --project GestorVideojuegos.API --launch-profile http"
start "Frontend - Gestor de Videojuegos" cmd /k "cd frontend-angular && (if not exist node_modules npm install) && npm start -- --open"

@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo ============================================
echo   Levantando Odoo 20 + PostgreSQL (Docker)
echo ============================================

docker info >nul 2>&1
if errorlevel 1 (
  echo.
  echo [ERROR] Docker Desktop no esta abierto. Abrelo, espera a que diga "Engine running" y vuelve a ejecutar este archivo.
  pause
  exit /b 1
)

if not exist ".env" (
  echo Creando .env con una contrasena aleatoria para PostgreSQL...
  for /f %%p in ('powershell -NoProfile -Command "-join ((48..57)+(65..90)+(97..122) | Get-Random -Count 20 | ForEach-Object {[char]$_})"') do echo PG_PASSWORD=%%p> .env
)

docker compose up -d
echo.
docker compose ps
echo.
echo Si "odoo" esta Up, abre http://localhost:8069 en el navegador.
pause

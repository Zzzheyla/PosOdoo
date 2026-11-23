# Vuelve a la configuración de una sola computadora (frontend -> API en localhost).
$front = Join-Path $PSScriptRoot "..\frontend"
Copy-Item (Join-Path $front ".env.example") (Join-Path $front ".env") -Force
Write-Host "frontend\.env restaurado (API en http://localhost:5080). Reinicie el frontend con iniciar-frontend.ps1"

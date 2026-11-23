# Instala dependencias (si faltan) y arranca el frontend en http://localhost:5173
$front = Join-Path $PSScriptRoot "..\frontend"
Push-Location $front
if (-not (Test-Path ".env")) { Copy-Item ".env.example" ".env" }
if (-not (Test-Path "node_modules")) { npm install --no-audit --no-fund }
Pop-Location
Start-Process cmd -ArgumentList "/c", "cd /d `"$front`" && npm run dev > ..\.tmp\frontend.log 2>&1" -WindowStyle Hidden
Write-Host "Frontend iniciando en http://localhost:5173"

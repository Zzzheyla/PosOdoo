# Arranca la API .NET en segundo plano (http://localhost:5080) y guarda el log en .tmp\backend.log
$root = Join-Path $PSScriptRoot ".."
Get-Process -Name "PosOdoo.WebApi" -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force -Path "$root\.tmp" | Out-Null
Start-Process dotnet -ArgumentList "run --project `"$root\backend\src\PosOdoo.WebApi`" --launch-profile http" `
  -WindowStyle Hidden -RedirectStandardOutput "$root\.tmp\backend.log" -RedirectStandardError "$root\.tmp\backend.err.log"
Write-Host "Backend iniciando en http://localhost:5080 (Swagger: http://localhost:5080/swagger)"

# Arranca la API .NET en segundo plano y guarda el log en .tmp\backend.log
#   .\iniciar-backend.ps1        -> solo esta computadora (http://localhost:5080)
#   .\iniciar-backend.ps1 -Red   -> accesible desde otras computadoras de la red (http://<IP>:5080)
param([switch]$Red)
$root = Join-Path $PSScriptRoot ".."
$perfil = if ($Red) { "red" } else { "http" }
Get-Process -Name "PosOdoo.WebApi" -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force -Path "$root\.tmp" | Out-Null
Start-Process dotnet -ArgumentList "run --project `"$root\backend\src\PosOdoo.WebApi`" --launch-profile $perfil" `
  -WindowStyle Hidden -RedirectStandardOutput "$root\.tmp\backend.log" -RedirectStandardError "$root\.tmp\backend.err.log"
Write-Host "Backend iniciando (perfil $perfil) en el puerto 5080. Swagger: http://localhost:5080/swagger"

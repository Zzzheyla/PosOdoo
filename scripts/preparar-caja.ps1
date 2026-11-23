# PC 2 (CAJA): solo el frontend React. Se conecta a la API .NET de la PC 1 por la red.
#   .\scripts\preparar-caja.ps1 -ServidorIp 192.168.1.20
param([Parameter(Mandatory = $true)][string]$ServidorIp)
$ErrorActionPreference = "Continue"
$front = Join-Path $PSScriptRoot "..\frontend"

Write-Host "== Probando la conexión con la API en $ServidorIp`:5080 ..."
$ok = Test-NetConnection $ServidorIp -Port 5080 -InformationLevel Quiet -WarningAction SilentlyContinue
if (-not $ok) {
  Write-Host "[ERROR] No hay conexión con $ServidorIp`:5080."
  Write-Host "  - ¿Las dos computadoras están en la MISMA red WiFi o hotspot?"
  Write-Host "  - ¿En la PC 1 se ejecutó preparar-servidor.ps1 como administrador?"
  Write-Host "  - ¿La IP es la correcta? (la muestra preparar-servidor.ps1)"
  exit 1
}
Write-Host "[OK] La API responde."

# El navegador habla solo con este Vite; Vite reenvía /api a la PC 1 (sin CORS, sin exponer Odoo).
Set-Content -Encoding ascii (Join-Path $front ".env") @(
  "VITE_API_BASE_URL=",
  "VITE_API_PROXY_TARGET=http://$ServidorIp`:5080"
)

Push-Location $front
if (-not (Test-Path "node_modules")) { npm install --no-audit --no-fund }
Pop-Location

Get-CimInstance Win32_Process -Filter "Name='node.exe'" | Where-Object { $_.CommandLine -like '*vite*' } |
  ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
& "$PSScriptRoot\iniciar-frontend.ps1"
Start-Sleep -Seconds 8
Start-Process "http://localhost:5173"
Write-Host "Caja lista: http://localhost:5173 (conectada a la API de $ServidorIp)"

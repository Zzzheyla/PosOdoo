# Publica el POS en la red local SIN dominio: compila el frontend, publica la API .NET (Release) con el
# frontend adentro y la deja escuchando en el puerto 5080 de todas las interfaces de red.
# Desde cualquier computadora o celular de la misma red (WiFi, hotspot o cable) se abre en el navegador:
#     http://<IP de esta computadora>:5080
# Las otras computadoras NO necesitan instalar nada. Odoo y la API key nunca salen de esta computadora.
#
# Ejecutar en PowerShell COMO ADMINISTRADOR (para abrir el puerto 5080 en el firewall):
#   powershell -ExecutionPolicy Bypass -File .\scripts\publicar.ps1
#   powershell -ExecutionPolicy Bypass -File .\scripts\publicar.ps1 -OdooUrl http://<IP-de-la-PC-con-Odoo>:8069   # Odoo en otra PC
#   powershell -ExecutionPolicy Bypass -File .\scripts\publicar.ps1 -Detener     # apaga la versión publicada
param([switch]$Detener, [int]$Puerto = 5080, [string]$OdooUrl = "")
$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$salida = Join-Path $root "publicado"
$tmp = Join-Path $root ".tmp"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
function Ok($t) { Write-Host "  OK  $t" -ForegroundColor Green }
function Falla($t) { Write-Host "  ERROR  $t" -ForegroundColor Red; exit 1 }

Get-Process -Name "PosOdoo.WebApi" -ErrorAction SilentlyContinue | Stop-Process -Force
Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" -ErrorAction SilentlyContinue |
  Where-Object { $_.CommandLine -match "PosOdoo\.WebApi" } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
if ($Detener) { Ok "Versión publicada detenida"; exit 0 }

Write-Host "`n== 1. Firewall" -ForegroundColor Cyan
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($isAdmin) {
  if (-not (Get-NetFirewallRule -DisplayName "PosOdoo $Puerto" -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName "PosOdoo $Puerto" -Direction Inbound -Protocol TCP -LocalPort $Puerto -Action Allow -Profile Any | Out-Null
  }
  Ok "Puerto $Puerto abierto en el firewall de Windows"
} else {
  Write-Host "  AVISO  Sin permisos de administrador: las otras PCs no podrán entrar hasta abrir el puerto $Puerto." -ForegroundColor Yellow
  Write-Host "         Cierre esta ventana, abra PowerShell con 'Ejecutar como administrador' y repita." -ForegroundColor Yellow
}

Write-Host "`n== 2. Odoo" -ForegroundColor Cyan
if ($OdooUrl) {
  # Odoo corre en OTRA computadora de la red (la IP cambia según el lugar: se pasa al publicar).
  $OdooUrl = $OdooUrl.TrimEnd("/")
  try { $r = Invoke-WebRequest "$OdooUrl/web/login" -UseBasicParsing -TimeoutSec 10; Ok "Odoo remoto responde en $OdooUrl" }
  catch { Falla "No se alcanza Odoo en $OdooUrl. Revise la IP, que Odoo esté encendido y el firewall (puerto 8069)." }
} else {
  docker info *> $null; if ($LASTEXITCODE -ne 0) { Falla "Docker Desktop no está abierto" }
  docker compose -p odoo -f (Join-Path $root "odoo\docker-compose.yml") --env-file (Join-Path $root "odoo\.env") up -d 2>&1 | Out-Null
  Ok "Odoo y PostgreSQL en ejecución (solo accesibles desde esta computadora)"
}

Write-Host "`n== 3. Compilar el frontend" -ForegroundColor Cyan
Push-Location (Join-Path $root "frontend")
if (-not (Test-Path "node_modules")) { npm ci --no-audit --no-fund 2>&1 | Select-Object -Last 1 | Out-Host }
# Sin VITE_API_BASE_URL: el navegador llama a /api en el mismo servidor que le entregó la página.
$env:VITE_API_BASE_URL = ""
npm run build 2>&1 | Select-String -Pattern "built in|error" | Out-Host
$okFront = $LASTEXITCODE -eq 0
Remove-Item env:VITE_API_BASE_URL -ErrorAction SilentlyContinue
Pop-Location
if (-not $okFront) { Falla "No se pudo compilar el frontend" }
Ok "frontend\dist"

Write-Host "`n== 4. Publicar la API .NET (Release) con el frontend adentro" -ForegroundColor Cyan
if (Test-Path $salida) { Remove-Item $salida -Recurse -Force }
dotnet publish (Join-Path $root "backend\src\PosOdoo.WebApi") -c Release -o $salida --nologo -v q 2>&1 |
  Select-String -Pattern "error|->" | Out-Host
if (-not (Test-Path (Join-Path $salida "PosOdoo.WebApi.dll"))) { Falla "dotnet publish no generó la API" }
Copy-Item (Join-Path $root "frontend\dist") (Join-Path $salida "wwwroot") -Recurse -Force
Ok "Carpeta publicado\ (API + frontend)"

Write-Host "`n== 5. Iniciar la versión publicada" -ForegroundColor Cyan
# Los secretos (API key de Odoo, clave del JWT) se leen de dotnet user-secrets de esta computadora.
$env:ASPNETCORE_URLS = "http://0.0.0.0:$Puerto"
$env:ASPNETCORE_ENVIRONMENT = "Production"
if ($OdooUrl) { $env:Odoo__BaseUrl = $OdooUrl }
Start-Process dotnet -ArgumentList "`"$(Join-Path $salida 'PosOdoo.WebApi.dll')`"" -WorkingDirectory $salida -WindowStyle Hidden `
  -RedirectStandardOutput (Join-Path $tmp "publicado.log") -RedirectStandardError (Join-Path $tmp "publicado.err.log")
Remove-Item env:ASPNETCORE_URLS, env:ASPNETCORE_ENVIRONMENT, env:Odoo__BaseUrl -ErrorAction SilentlyContinue
$fin = (Get-Date).AddSeconds(60); $arriba = $false
while (-not $arriba -and (Get-Date) -lt $fin) {
  Start-Sleep -Seconds 2
  try { $arriba = (Invoke-WebRequest "http://localhost:$Puerto/" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }
}
if (-not $arriba) { Falla "La API no respondió. Revise .tmp\publicado.err.log" }
Ok "Publicado en el puerto $Puerto (log: .tmp\publicado.log)"

$ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object {
  $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" -and $_.InterfaceAlias -notmatch "vEthernet|WSL|Loopback|VirtualBox|VMware" }
Write-Host "`n==================== PUBLICADO ====================" -ForegroundColor Green
Write-Host " En esta computadora:   http://localhost:$Puerto"
Write-Host " Desde otra PC o celular de la MISMA red, abra en el navegador:"
foreach ($ip in $ips) {
  $estado = try { if ((Invoke-WebRequest "http://$($ip.IPAddress):$Puerto/" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200) { "responde" } } catch { "sin respuesta" }
  Write-Host ("   http://{0}:{1,-6} ({2}, {3})" -f $ip.IPAddress, $Puerto, $ip.InterfaceAlias, $estado)
}
Write-Host " No apague esta computadora ni cierre Docker Desktop mientras se usa el POS."
Write-Host " Para detenerlo:  .\scripts\publicar.ps1 -Detener"

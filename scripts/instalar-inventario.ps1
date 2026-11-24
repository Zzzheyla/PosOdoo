# Activa el INVENTARIO (stock) de Odoo en una base que ya existe: instala el módulo, carga el stock de los productos
# y desde entonces la API muestra el stock en el POS y no deja vender más unidades de las que hay.
# Con 1 millón de productos la instalación del módulo tarda unos 7 minutos (una sola vez).
# Las instalaciones nuevas (scripts\instalar-desde-cero.ps1) ya lo traen incluido.
#
# Uso (PowerShell, en la carpeta del proyecto, con Docker Desktop abierto):
#   powershell -ExecutionPolicy Bypass -File .\scripts\instalar-inventario.ps1
param([string]$BaseDatos = "pos_odoo")
$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$compose = Join-Path $root "odoo\docker-compose.yml"
$envFile = Join-Path $root "odoo\.env"
function Dc { docker compose -p odoo -f $compose --env-file $envFile @args }

docker info *> $null
if ($LASTEXITCODE -ne 0) { Write-Host "[ERROR] Docker Desktop no está abierto." -ForegroundColor Red; exit 1 }
Dc up -d 2>&1 | Out-Null
$fin = (Get-Date).AddSeconds(120)
do { Start-Sleep -Seconds 3; Dc exec -T db pg_isready -U odoo *> $null } while ($LASTEXITCODE -ne 0 -and (Get-Date) -lt $fin)

Write-Host "== 1. Instalar el módulo de inventario en '$BaseDatos' (con 1 millón de productos tarda ~7 minutos; no cierre la ventana)" -ForegroundColor Cyan
$inicio = Get-Date
$cmd = "odoo -d $BaseDatos -i pos_stock --stop-after-init --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD"
Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match "ERROR|CRITICAL|Traceback|modules loaded" } | Out-Host
Write-Host ("[OK] Módulo instalado en {0:N1} minutos." -f ((Get-Date) - $inicio).TotalMinutes) -ForegroundColor Green

Write-Host "== 2. Cargar el stock de los productos" -ForegroundColor Cyan
Dc cp (Join-Path $root "odoo\setup\inventario.py") odoo:/tmp/inventario.py 2>&1 | Out-Null
$cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/inventario.py"
$listo = $false
Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object {
  $linea = "$_"
  if ($linea -match "\[inventario\]") { Write-Host "   $linea"; if ($linea -match "LISTO") { $listo = $true } }
  elseif ($linea -match "Traceback|Error|Exception") { Write-Host "   $linea" -ForegroundColor Red }
}
Dc exec -T odoo rm -f /tmp/inventario.py 2>$null | Out-Null
if (-not $listo) { Write-Host "[ERROR] El stock no se cargó. Revise los mensajes de arriba." -ForegroundColor Red; exit 1 }

Write-Host "== 3. Reiniciar Odoo" -ForegroundColor Cyan
Dc restart odoo 2>&1 | Out-Null
Write-Host "[OK] Inventario activo. Reinicie la API (scripts\publicar.ps1) para que lea el stock." -ForegroundColor Green

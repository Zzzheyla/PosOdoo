# Carga 1 millón de registros por tabla DENTRO de Odoo (productos, clientes y ventas con su línea y su pago)
# y crea los índices para que la API responda en menos de 1 segundo. Tarda entre 5 y 15 minutos.
#
# Requisitos: haber ejecutado antes scripts\instalar-desde-cero.ps1 (crea los productos, el cliente
# de prueba y al menos una venta, que sirven de modelo). Docker Desktop abierto.
#
# Uso (PowerShell, en la carpeta del proyecto):
#   powershell -ExecutionPolicy Bypass -File .\scripts\carga-masiva.ps1
#   powershell -ExecutionPolicy Bypass -File .\scripts\carga-masiva.ps1 -Cantidad 100000   # prueba más corta
# Se puede repetir: solo agrega lo que falta para llegar a la cantidad pedida.
param(
  [int]$Cantidad = 1000000,
  [string]$BaseDatos = "pos_odoo",
  [int]$PosConfigId = 0
)
$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$compose = Join-Path $root "odoo\docker-compose.yml"
$envFile = Join-Path $root "odoo\.env"
function Dc { docker compose -p odoo -f $compose --env-file $envFile @args }

docker info *> $null
if ($LASTEXITCODE -ne 0) { Write-Host "[ERROR] Docker Desktop no está abierto." -ForegroundColor Red; exit 1 }
if (-not (Test-Path $envFile)) { Write-Host "[ERROR] Falta odoo\.env. Ejecute primero scripts\instalar-desde-cero.ps1" -ForegroundColor Red; exit 1 }
if ($PosConfigId -le 0) {
  $secreto = dotnet user-secrets list --project (Join-Path $root "backend\src\PosOdoo.WebApi") 2>$null | Select-String "^Odoo:PosConfigId = (\d+)"
  $PosConfigId = if ($secreto) { [int]$secreto.Matches[0].Groups[1].Value } else { 1 }
}

Write-Host "== Aplicando la configuración de PostgreSQL para 1 millón de registros (docker-compose.yml)" -ForegroundColor Cyan
Dc up -d 2>&1 | Out-Host
$fin = (Get-Date).AddSeconds(120)
do { Start-Sleep -Seconds 3; Dc exec -T db pg_isready -U odoo *> $null } while ($LASTEXITCODE -ne 0 -and (Get-Date) -lt $fin)

Write-Host "== Cargando $Cantidad registros por tabla en la base $BaseDatos (caja $PosConfigId)" -ForegroundColor Cyan
Write-Host "   No cierre esta ventana. Verá el avance cada 100 000 registros."
Dc cp (Join-Path $root "odoo\setup\carga_masiva.py") odoo:/tmp/carga_masiva.py 2>&1 | Out-Null
$cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/carga_masiva.py"
$inicio = Get-Date
$listo = $false
Dc exec -T -e "POS_CARGA_N=$Cantidad" -e "POS_CONFIG_ID=$PosConfigId" odoo sh -c $cmd 2>&1 | ForEach-Object {
  $linea = "$_"
  if ($linea -match "\[carga_masiva\]") { Write-Host "   $linea"; if ($linea -match "LISTO") { $listo = $true } }
  elseif ($linea -match "Traceback|Error|Exception") { Write-Host "   $linea" -ForegroundColor Red }
}
Dc exec -T odoo rm -f /tmp/carga_masiva.py 2>$null | Out-Null

if ($listo) {
  # Si el inventario está instalado, los productos nuevos también reciben stock.
  Dc cp (Join-Path $root "odoo\setup\inventario.py") odoo:/tmp/inventario.py 2>&1 | Out-Null
  $cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/inventario.py"
  Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match "\[inventario\]|Traceback" } | ForEach-Object { Write-Host "   $_" }
  Dc exec -T odoo rm -f /tmp/inventario.py 2>$null | Out-Null
}

if (-not $listo) { Write-Host "[ERROR] La carga no terminó. Revise los mensajes de arriba." -ForegroundColor Red; exit 1 }
Write-Host ("[OK] Carga terminada en {0:N1} minutos." -f ((Get-Date) - $inicio).TotalMinutes) -ForegroundColor Green
Write-Host "Ahora mida los tiempos con la API levantada:  .\scripts\medir-rendimiento.ps1"

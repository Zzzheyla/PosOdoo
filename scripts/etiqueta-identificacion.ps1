# En Odoo la columna del cliente se llama "RUC". El POS guarda ahí cédula, RUC o pasaporte, así que se muestra como "Identificación".
# Solo cambia la etiqueta en la lista y en la ficha de clientes (no toca datos). Se puede repetir sin problema.
# Uso (PowerShell, en la carpeta del proyecto, con Docker Desktop abierto):
#   powershell -ExecutionPolicy Bypass -File .\scripts\etiqueta-identificacion.ps1
param([string]$BaseDatos = "pos_odoo")
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$compose = Join-Path $root "odoo\docker-compose.yml"
$envFile = Join-Path $root "odoo\.env"
function Dc { docker compose -p odoo -f $compose --env-file $envFile @args }
Dc cp (Join-Path $root "odoo\setup\identificacion.py") odoo:/tmp/identificacion.py 2>&1 | Out-Null
$cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/identificacion.py"
Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match "creada|ya existe|sin vista|ERROR|Traceback" } | Out-Host
Dc exec -T odoo rm -f /tmp/identificacion.py 2>$null | Out-Null
Write-Host "[OK] Recargue Odoo con Ctrl+F5: la columna dice 'Identificación'." -ForegroundColor Green

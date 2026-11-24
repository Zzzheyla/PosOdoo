# Crea en Odoo las cajas (Caja 1, 2 y 3), los cajeros de prueba y la asignación usuario -> caja. Se puede repetir sin problema.
# La primera pasada crea el campo "Cajeros asignados" y pide reiniciar; el script lo hace solo y vuelve a correr.
# Uso (PowerShell, en la carpeta del proyecto, con Docker Desktop abierto):
#   powershell -ExecutionPolicy Bypass -File .\scripts\instalar-cajas.ps1
param([string]$BaseDatos = "pos_odoo")
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$compose = Join-Path $root "odoo\docker-compose.yml"
$envFile = Join-Path $root "odoo\.env"
function Dc { docker compose -p odoo -f $compose --env-file $envFile @args }
function Correr {
    $cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/cajas.py"
    return @(Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object { "$_" })
}
Dc cp (Join-Path $root "odoo\setup\cajas.py") odoo:/tmp/cajas.py 2>&1 | Out-Null
$salida = Correr
if ($salida -match "REINICIAR") {
    Write-Host "Campo creado; reiniciando Odoo para cargarlo..." -ForegroundColor Yellow
    Dc restart odoo 2>&1 | Out-Null
    Start-Sleep -Seconds 25
    $salida = Correr
}
$salida | Where-Object { $_ -match "caja|Caja|usuario|CAJAS_LISTAS|ERROR|Traceback" } | Out-Host
Dc exec -T odoo rm -f /tmp/cajas.py 2>$null | Out-Null
if ($salida -match "CAJAS_LISTAS") {
    Write-Host "[OK] Cajas listas: carlos@posodoo.local -> Caja 1, maria@posodoo.local -> Caja 2, ana@posodoo.local -> Caja 3." -ForegroundColor Green
} else {
    Write-Host "[!] No terminó bien; ejecute el script otra vez." -ForegroundColor Red
}

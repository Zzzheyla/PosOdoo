# Instala y levanta TODO el proyecto desde cero en una computadora nueva:
#   Odoo 20 + PostgreSQL (Docker) -> base "pos_odoo" de Ecuador con Punto de Venta configurado
#   -> secretos del backend -> pruebas -> backend (5080) y frontend (5173) corriendo.
#
# Uso (desde la carpeta del repositorio, en PowerShell):
#   powershell -ExecutionPolicy Bypass -File .\scripts\instalar-desde-cero.ps1
#
# Opciones:
#   -BaseDatos pos_odoo       nombre de la base en Odoo
#   -ClaveAdminOdoo admin     contraseña del usuario "admin" de Odoo (http://localhost:8069)
#   -ClaveAna / -ClaveCarlos  contraseñas de las cuentas de prueba del POS
#   -Reinstalar               BORRA la base si ya existe y la crea de nuevo
#   -SinIniciar               no deja corriendo backend y frontend al final
#   -Prueba                   ensayo aislado: otro proyecto Docker (posprueba) en el puerto 8070,
#                             backend temporal en 5081, sin tocar user-secrets ni evidencias
param(
  [string]$BaseDatos = "pos_odoo",
  [string]$ClaveAdminOdoo = "admin",
  [string]$ClaveAna = "ana12345",
  [string]$ClaveCarlos = "carlos12345",
  [switch]$Reinstalar,
  [switch]$SinIniciar,
  [switch]$Prueba
)
$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$compose = Join-Path $root "odoo\docker-compose.yml"
$web = Join-Path $root "backend\src\PosOdoo.WebApi"
$loginAna = "ana@posodoo.local"; $loginCarlos = "carlos@posodoo.local"

if ($Prueba) {
  $proyecto = "posprueba"; $puertoOdoo = 8070; $puertoApi = 5081
  $tmp = Join-Path $root ".tmp\prueba"; $envFile = Join-Path $tmp "odoo.env"
} else {
  $proyecto = "odoo"; $puertoOdoo = 8069; $puertoApi = 5080
  $tmp = Join-Path $root ".tmp"; $envFile = Join-Path $root "odoo\.env"
}
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
$odooUrl = "http://127.0.0.1:$puertoOdoo"; $apiUrl = "http://localhost:$puertoApi"

function Paso($n, $t) { Write-Host ""; Write-Host "=== [$n] $t" -ForegroundColor Cyan }
function Ok($t) { Write-Host "  OK  $t" -ForegroundColor Green }
function Falla($t) { Write-Host "  ERROR  $t" -ForegroundColor Red; exit 1 }
function Dc { docker compose -p $proyecto -f $compose --env-file $envFile @args }
function TextoAleatorio($n) { -join ((48..57) + (65..90) + (97..122) | Get-Random -Count $n | ForEach-Object { [char]$_ }) }
function Esperar($url, $segundos, $que) {
  $fin = (Get-Date).AddSeconds($segundos)
  while ((Get-Date) -lt $fin) {
    try { Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 5 | Out-Null; return $true }
    catch { if ($_.Exception.Response) { return $true } }
    Start-Sleep -Seconds 3
  }
  Falla "$que no respondió en $segundos s ($url)"
}

# ---------------------------------------------------------------- 1
Paso 1 "Revisar programas necesarios"
docker info *> $null; if ($LASTEXITCODE -ne 0) { Falla "Docker Desktop no está abierto. Ábralo, espere 'Engine running' y vuelva a ejecutar." }
Ok "Docker Desktop"
$sdk = (dotnet --list-sdks 2>$null) -join " "; if ($sdk -notmatch "(^| )10\.") { Falla ".NET SDK 10 no está instalado (https://dotnet.microsoft.com/download/dotnet/10.0)" }
Ok ".NET SDK 10"
$node = (node -v 2>$null); if (-not $node -or [int]($node.TrimStart('v').Split('.')[0]) -lt 20) { Falla "Node.js 20 o superior no está instalado (https://nodejs.org)" }
Ok "Node.js $node"

# ---------------------------------------------------------------- 2
Paso 2 "Levantar Odoo 20 y PostgreSQL en Docker (proyecto '$proyecto', puerto $puertoOdoo)"
if (-not (Test-Path $envFile)) {
  "PG_PASSWORD=$(TextoAleatorio 20)`nODOO_PORT=$puertoOdoo" | Set-Content -Encoding ascii $envFile
  Ok "Creado $envFile con una contraseña aleatoria para PostgreSQL"
}
Dc up -d 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { Falla "docker compose up falló" }
Esperar "$odooUrl/web/login" 240 "Odoo" | Out-Null
Ok "Odoo responde en $odooUrl"

# ---------------------------------------------------------------- 3
Paso 3 "Crear la base '$BaseDatos' (Ecuador, español, sin datos de demostración)"
$existe = (Dc exec -T db psql -U odoo -d postgres -tAc "select 1 from pg_database where datname='$BaseDatos'" 2>$null) -join ""
if ($existe.Trim() -eq "1" -and -not $Reinstalar) {
  Falla "La base '$BaseDatos' ya existe. Para borrarla y crearla de nuevo use -Reinstalar (se pierden sus ventas)."
}
$force = if ($Reinstalar) { "--force" } else { "" }
$cmd = "odoo db --db_host `$HOST --db_user `$USER --db_password `$PASSWORD init $BaseDatos $force --language es_EC --country EC --username admin --password '$ClaveAdminOdoo'"
Dc exec -T odoo sh -c $cmd 2>&1 | Select-String -Pattern "ERROR|CRITICAL|Traceback" | Out-Host
if ($LASTEXITCODE -ne 0) { Falla "No se pudo crear la base" }
Ok "Base creada (admin / la contraseña indicada en -ClaveAdminOdoo)"

Paso 4 "Instalar Punto de Venta con inventario (instala también la contabilidad de Ecuador)"
$cmd = "odoo -d $BaseDatos -i point_of_sale,pos_stock --stop-after-init --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD"
Dc exec -T odoo sh -c $cmd 2>&1 | Select-String -Pattern "ERROR|CRITICAL|Traceback" | Out-Host
if ($LASTEXITCODE -ne 0) { Falla "No se pudo instalar point_of_sale" }
Ok "Módulos point_of_sale y pos_stock (inventario) instalados"

# ---------------------------------------------------------------- 5
Paso 5 "Configurar el POS en Odoo: IVA 15 %, productos, usuarios, API key, caja abierta"
Dc cp (Join-Path $root "odoo\setup\configurar_pos.py") odoo:/tmp/configurar_pos.py 2>&1 | Out-Null
Dc exec -T odoo rm -f /tmp/posodoo-resultado.json 2>$null | Out-Null
$cmd = "odoo shell -d $BaseDatos --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/configurar_pos.py"
Dc exec -T -e "POS_ANA_LOGIN=$loginAna" -e "POS_ANA_PASS=$ClaveAna" -e "POS_CARLOS_LOGIN=$loginCarlos" -e "POS_CARLOS_PASS=$ClaveCarlos" odoo sh -c $cmd 2>&1 |
  ForEach-Object { "$_" } | Where-Object { $_ -match "\[configurar_pos\]|Error|Exception|Traceback" } | Out-Host
$resultadoJson = Join-Path $tmp "odoo-resultado.json"
Remove-Item $resultadoJson -ErrorAction SilentlyContinue
Dc cp odoo:/tmp/posodoo-resultado.json $resultadoJson 2>&1 | Out-Null
if (-not (Test-Path $resultadoJson)) { Falla "La configuración de Odoo no terminó (vea los mensajes de arriba)" }
$r = Get-Content $resultadoJson -Raw | ConvertFrom-Json
Dc exec -T odoo rm -f /tmp/posodoo-resultado.json 2>$null | Out-Null
# Inventario: stock inicial de los productos (la API no deja vender más unidades de las que hay).
Dc cp (Join-Path $root "odoo\setup\inventario.py") odoo:/tmp/inventario.py 2>&1 | Out-Null
$cmd = "odoo shell -d $BaseDatos --no-http --db_host `$HOST --db_user `$USER --db_password `$PASSWORD < /tmp/inventario.py"
Dc exec -T odoo sh -c $cmd 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match "\[inventario\]|Traceback" } | Out-Host
Dc exec -T odoo rm -f /tmp/inventario.py 2>$null | Out-Null
Dc restart odoo 2>&1 | Out-Null
Esperar "$odooUrl/web/login" 120 "Odoo" | Out-Null
Ok "Caja (pos.config) $($r.pos_config_id), sesión $($r.session_id) $($r.session_state), productos $($r.product_ids -join ', ')"

# Archivos locales (carpeta .tmp, ignorada por Git)
$keyFile = Join-Path $tmp "odoo-api-key.txt"
$r.api_key | Set-Content -Encoding ascii $keyFile
"$loginAna $ClaveAna`n$loginCarlos $ClaveCarlos" | Set-Content -Encoding ascii (Join-Path $tmp "usuarios-prueba.txt")
Ok "API key guardada en $keyFile; cuentas de prueba en $tmp\usuarios-prueba.txt"

# ---------------------------------------------------------------- 6
Paso 6 "Secretos del backend"
if ($Prueba) {
  Ok "Modo prueba: no se tocan los user-secrets (se usan variables de entorno)"
} else {
  & (Join-Path $PSScriptRoot "configurar-secretos.ps1") -KeyFile $keyFile
  dotnet user-secrets set "Odoo:Database" $BaseDatos --project $web | Out-Null
  dotnet user-secrets set "Odoo:PosConfigId" "$($r.pos_config_id)" --project $web | Out-Null
}

# ---------------------------------------------------------------- 7
Paso 7 "Compilar y ejecutar pruebas unitarias del backend"
dotnet test (Join-Path $root "backend\PosOdoo.slnx") --nologo -v q 2>&1 | Select-String -Pattern "Passed!|Failed!|Correcto|error" | Out-Host
if ($LASTEXITCODE -ne 0) { Falla "Fallaron las pruebas del backend" }
Ok "Pruebas del backend"

Paso 8 "Instalar dependencias y ejecutar pruebas del frontend"
Push-Location (Join-Path $root "frontend")
if (-not (Test-Path ".env")) { Copy-Item ".env.example" ".env" }
if (-not (Test-Path "node_modules")) { npm ci --no-audit --no-fund 2>&1 | Select-Object -Last 2 | Out-Host }
npm test 2>&1 | Select-String -Pattern "Tests |Test Files|FAIL" | Out-Host
$frontOk = $LASTEXITCODE -eq 0
Pop-Location
if (-not $frontOk) { Falla "Fallaron las pruebas del frontend" }
Ok "Pruebas del frontend"

# ---------------------------------------------------------------- 9
Paso 9 "Levantar el backend y probar la API de punta a punta contra Odoo"
Get-Process -Name "PosOdoo.WebApi" -ErrorAction SilentlyContinue | Where-Object { -not $Prueba } | Stop-Process -Force
$env:ASPNETCORE_ENVIRONMENT = "Development"
if ($Prueba) {
  $env:Odoo__BaseUrl = $odooUrl; $env:Odoo__Database = $BaseDatos; $env:Odoo__ApiKey = $r.api_key
  $env:Odoo__PosConfigId = "$($r.pos_config_id)"; $env:ASPNETCORE_URLS = "http://127.0.0.1:$puertoApi"
  $args9 = "run --project `"$web`" --no-launch-profile"
} else {
  $args9 = "run --project `"$web`" --launch-profile http"
}
$api = Start-Process dotnet -ArgumentList $args9 -WindowStyle Hidden -PassThru `
  -RedirectStandardOutput (Join-Path $tmp "backend.log") -RedirectStandardError (Join-Path $tmp "backend.err.log")
foreach ($v in "Odoo__BaseUrl", "Odoo__Database", "Odoo__ApiKey", "Odoo__PosConfigId", "ASPNETCORE_URLS") { Remove-Item "env:$v" -ErrorAction SilentlyContinue }
Esperar "$apiUrl/swagger/v1/swagger.json" 180 "El backend" | Out-Null
Ok "Backend en $apiUrl (Swagger: $apiUrl/swagger)"

$opcionesApi = @{ Api = $apiUrl; Credenciales = (Join-Path $tmp "usuarios-prueba.txt") }
if ($Prueba) { $opcionesApi.Salida = Join-Path $tmp "evidencias"; $opcionesApi.SinOpenApi = $true }
$salida = & (Join-Path $PSScriptRoot "probar-api-dotnet.ps1") @opcionesApi
$malas = if ("$salida" -match "inesperados=(\d+)") { [int]$Matches[1] } else { 99 }
if ($malas -gt 0) { Write-Host "  ATENCION  $malas llamadas no devolvieron el estado esperado (vea arriba)" -ForegroundColor Yellow }
else { Ok "Todas las llamadas devolvieron el estado esperado" }

if ($Prueba) {
  Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue
  Get-CimInstance Win32_Process -Filter "Name='PosOdoo.WebApi.exe'" | Where-Object { $_.ParentProcessId -eq $api.Id } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
  Write-Host ""
  Write-Host "Ensayo terminado. Para borrar el Odoo de prueba: docker compose -p posprueba -f odoo\docker-compose.yml --env-file .tmp\prueba\odoo.env down -v"
  exit 0
}

# ---------------------------------------------------------------- 10
if ($SinIniciar) {
  Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue
  Get-Process -Name "PosOdoo.WebApi" -ErrorAction SilentlyContinue | Stop-Process -Force
} else {
  Paso 10 "Levantar el frontend"
  & (Join-Path $PSScriptRoot "iniciar-frontend.ps1")
}

Paso 11 "Crear las cajas y asignar cajeros"
& (Join-Path $PSScriptRoot "instalar-cajas.ps1") -BaseDatos $BaseDatos

Write-Host ""
Write-Host "==================== LISTO ====================" -ForegroundColor Green
Write-Host " POS (frontend):  http://localhost:5173"
Write-Host "   Administradora: $loginAna / $ClaveAna   (ve todas las ventas)"
Write-Host "   Cajero:         $loginCarlos / $ClaveCarlos   (Caja 1; maria@posodoo.local / maria12345 -> Caja 2)"
Write-Host " API + Swagger:   http://localhost:5080/swagger"
Write-Host " Odoo:            http://localhost:8069   (admin / $ClaveAdminOdoo, base $BaseDatos)"
Write-Host " Logs:            .tmp\backend.log, .tmp\frontend.log"
Write-Host " Siguiente vez:   cd odoo; docker compose up -d; cd ..; .\scripts\iniciar-backend.ps1; .\scripts\iniciar-frontend.ps1"
Write-Host " Cómo funciona:   docs\guia-para-companeros.md"
Write-Host " 1 millón de registros:  .\scripts\carga-masiva.ps1   y luego   .\scripts\medir-rendimiento.ps1"
Write-Host " Publicar en la red:     .\scripts\publicar.ps1   (como administrador; otras PCs entran por http://<IP>:5080)"

# Mide el tiempo de respuesta de la API .NET (que consulta Odoo) con filtros reales y muestra si cada
# consulta responde en menos de 1 segundo. Guarda la evidencia en docs\evidencias\rendimiento.md.
#
# Requisitos: la API levantada (iniciar-backend.ps1 o publicar.ps1) y las cuentas de prueba en
# .tmp\usuarios-prueba.txt (las crea instalar-desde-cero.ps1). Para la prueba del millón, antes: carga-masiva.ps1
#
# Uso:  .\scripts\medir-rendimiento.ps1                 (API en http://localhost:5080)
#       .\scripts\medir-rendimiento.ps1 -Api http://192.168.43.20:5080
param(
  [string]$Api = "http://localhost:5080",
  [string]$Credenciales = "",
  [int]$Repeticiones = 3,
  [int]$LimiteMs = 1000
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
if (-not $Credenciales) { $Credenciales = Join-Path $root ".tmp\usuarios-prueba.txt" }
if (-not (Test-Path $Credenciales)) { Write-Host "[ERROR] No existe $Credenciales (lo crea instalar-desde-cero.ps1)." -ForegroundColor Red; exit 1 }
$cred = @(Get-Content $Credenciales | Where-Object { $_.Trim() })
$admin = $cred[0].Trim() -split '\s+'

function Token($login, $clave) {
  $body = @{ login = $login; password = $clave } | ConvertTo-Json
  (Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType "application/json" -Body $body).accessToken
}
try { $token = Token $admin[0] $admin[1] } catch { Write-Host "[ERROR] No se pudo iniciar sesión en $Api ($($_.Exception.Message))" -ForegroundColor Red; exit 1 }
$h = @{ Authorization = "Bearer $token" }

$hoy = [DateTime]::Today.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", [Globalization.CultureInfo]::InvariantCulture)
$mes = [DateTime]::Today.AddDays(-29).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", [Globalization.CultureInfo]::InvariantCulture)
$casos = [ordered]@{
  "Catálogo inicial"                         = "/api/products"
  "Categorías del POS"                       = "/api/products/categories"
  "Filtro por categoría"                     = "/api/products?categoryId=1"
  "Nombre 'cua' (al tipear)"                 = "/api/products?name=cua"
  "Nombre 'Cuaderno'"                        = "/api/products?name=Cuaderno"
  "Nombre 'Norma'"                           = "/api/products?name=Norma"
  "Nombre 'Cuaderno Norma'"                  = "/api/products?name=Cuaderno%20Norma"
  "Nombre sin tilde 'boli' (Bolígrafo)"      = "/api/products?name=boli"
  "Nombre sin tilde 'lapiz' (Lápiz)"         = "/api/products?name=lapiz"
  "Código CM-0500000"                        = "/api/products?code=CM-0500000"
  "Código parcial 'CM-0500'"                 = "/api/products?code=CM-0500"
  "Código de barras 7790999999"              = "/api/products?barcode=7790999999"
  "Nombre + código + código de barras"       = "/api/products?name=Cuaderno&code=CM-00&barcode=779"
  "Categoría + nombre"                       = "/api/products?categoryId=4&name=Norma"
  "Cliente por pasaporte PCM0999999"         = "/api/customers/PCM0999999"
  "Historial página 1"                       = "/api/sales?page=1&pageSize=10"
  "Historial página 50 000"                  = "/api/sales?page=50000&pageSize=10"
  "Historial: canceladas"                    = "/api/sales?pageSize=10&state=cancel"
  "Historial: hoy"                           = "/api/sales?pageSize=10&from=$hoy"
  "Historial: 30 días + facturadas"          = "/api/sales?pageSize=10&state=invoiced&from=$mes"
  "Historial: N.º de orden '0000123'"        = "/api/sales?pageSize=10&number=0000123"
  "Historial: cliente 'Cliente Prueba'"      = "/api/sales?pageSize=10&customer=Cliente%20Prueba"
  "Historial: cliente 'Cliente' (común)"     = "/api/sales?pageSize=10&customer=Cliente"
  "Historial: identificación '0000012'"      = "/api/sales?pageSize=10&identification=0000012"
  "Historial: N.º + cliente combinados"      = "/api/sales?pageSize=10&number=000012&customer=Cliente"
  "Detalle de una venta"                     = "/api/sales/500000"
}

Write-Host ("{0,-40} {1,9} {2,10}  {3}" -f "Consulta", "Peor (ms)", "Registros", "Resultado")
$filas = @(); $lentas = 0; $peor = 0
foreach ($nombre in $casos.Keys) {
  $ruta = $casos[$nombre]; $tiempos = @(); $registros = ""; $estado = "OK"
  for ($i = 0; $i -lt $Repeticiones; $i++) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    try {
      $r = Invoke-WebRequest "$Api$ruta" -Headers $h -UseBasicParsing
      $sw.Stop()
      $json = $r.Content | ConvertFrom-Json
      $registros = if ($null -eq $json) { "0" } elseif ($json.PSObject.Properties.Name -contains "totalIsCapped" -and $json.totalIsCapped) { "> {0:N0}" -f $json.totalCount } elseif ($json.PSObject.Properties.Name -contains "totalCount") { "{0:N0}" -f $json.totalCount } elseif ($json -is [array]) { "$($json.Count)" } else { "1" }
    } catch {
      $sw.Stop(); $codigo = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
      $estado = "HTTP $codigo"; $registros = "-"
    }
    $tiempos += $sw.ElapsedMilliseconds
  }
  $ms = ($tiempos | Measure-Object -Maximum).Maximum
  if ($estado -eq "OK" -and $ms -ge $LimiteMs) { $estado = "LENTO" }
  if ($estado -ne "OK") { $lentas++ }
  if ($ms -gt $peor) { $peor = $ms }
  $color = if ($estado -eq "OK") { "Green" } else { "Red" }
  Write-Host ("{0,-40} {1,9} {2,10}  {3}" -f $nombre, $ms, $registros, $estado) -ForegroundColor $color
  $filas += "| $nombre | ``$ruta`` | $ms | $registros | $estado |"
}

$conteo = (Invoke-RestMethod "$Api/api/sales?pageSize=1" -Headers $h).totalCount
$resumen = "Peor tiempo: $peor ms. Consultas sobre $LimiteMs ms o con error: $lentas de $($casos.Count)."
Write-Host ""; Write-Host $resumen -ForegroundColor $(if ($lentas -eq 0) { "Green" } else { "Yellow" })

$md = @(
  "# Rendimiento de la API con datos masivos en Odoo", "",
  "- Fecha: $((Get-Date).ToString('yyyy-MM-dd HH:mm')) · Equipo: $env:COMPUTERNAME · API: $Api",
  "- Ventas registradas en Odoo: $("{0:N0}" -f $conteo)",
  "- Cada consulta se ejecutó $Repeticiones veces; se informa el **peor** tiempo, medido desde el cliente (incluye API .NET + Odoo + PostgreSQL).",
  "- $resumen", "",
  "| Consulta | Ruta | Peor (ms) | Registros | Resultado |", "|---|---|---:|---:|---|"
) + $filas
New-Item -ItemType Directory -Force -Path (Join-Path $root "docs\evidencias") | Out-Null
$md -join "`n" | Set-Content -Encoding utf8 (Join-Path $root "docs\evidencias\rendimiento.md")
Write-Host "Evidencia guardada en docs\evidencias\rendimiento.md"
if ($lentas -gt 0) { exit 1 }

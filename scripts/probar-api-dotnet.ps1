# Prueba de punta a punta: API .NET -> Odoo, con cuentas reales de Odoo (cajero y administrador).
# Credenciales de prueba en .tmp\usuarios-prueba.txt (ignorado por Git), una por línea: "<correo> <contraseña>"
#   línea 1 = administrador del POS, línea 2 = cajero.
# Guarda evidencias en docs\evidencias\api-dotnet (contraseñas y tokens se ocultan con ***).
# Si el nombre de la prueba termina en un código (p. ej. "-401"), se compara con el obtenido y se marca INESPERADO si difiere.
param(
  [string]$Api = "http://localhost:5080",
  [string]$Credenciales = "",
  [string]$Salida = "",
  [switch]$SinOpenApi
)
$root = Join-Path $PSScriptRoot ".."
if (-not $Credenciales) { $Credenciales = Join-Path $root ".tmp\usuarios-prueba.txt" }
$out = if ($Salida) { $Salida } else { Join-Path $root "docs\evidencias\api-dotnet" }
New-Item -ItemType Directory -Force -Path $out, (Join-Path $root ".tmp") | Out-Null
Get-ChildItem $out -Filter *.json -ErrorAction SilentlyContinue | Move-Item -Destination { Join-Path $root ".tmp\$($_.Name)" } -Force

$script:inesperados = 0
$cred = Get-Content $Credenciales | Where-Object { $_.Trim() }
$admin = ($cred[0].Trim() -split '\s+'); $cajero = ($cred[1].Trim() -split '\s+')

function Call($id, $method, $path, $body = $null, $headers = @{}) {
  $json = if ($null -ne $body) { $body | ConvertTo-Json -Depth 10 -Compress } else { $null }
  try {
    $params = @{ Uri = "$Api$path"; Method = $method; Headers = $headers; UseBasicParsing = $true }
    if ($json) { $params.ContentType = "application/json; charset=utf-8"; $params.Body = [Text.Encoding]::UTF8.GetBytes($json) }
    $r = Invoke-WebRequest @params
    $status = [int]$r.StatusCode; $content = $r.Content
  } catch {
    $resp = $_.Exception.Response
    if ($resp) { $status = [int]$resp.StatusCode; $content = $_.ErrorDetails.Message; if (-not $content) { try { $content = (New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } catch { } } }
    else { $status = 0; $content = $_.Exception.Message }
  }
  $safeBody = $body
  if ($body -is [hashtable] -and $body.ContainsKey("password")) { $safeBody = $body.Clone(); $safeBody["password"] = "***" }
  $safeContent = if ($content) { $content -replace '"accessToken":"[^"]+"', '"accessToken":"***"' } else { $content }
  $safeHeaders = @{}; foreach ($k in $headers.Keys) { $safeHeaders[$k] = if ($k -eq "Authorization") { "Bearer ***" } else { $headers[$k] } }
  [ordered]@{ prueba = $id; request = [ordered]@{ method = $method; url = "$Api$path"; headers = $safeHeaders; body = $safeBody }; status = $status; response = $safeContent } |
    ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 (Join-Path $out "$id.json")
  $marca = if ($id -match '-(\d{3})$' -and [int]$Matches[1] -ne $status) { "  <-- INESPERADO (se esperaba $($Matches[1]))" } else { "" }
  if ($marca) { $script:inesperados++ }
  Write-Host ("{0,-44} HTTP {1}{2}" -f $id, $status, $marca)
  return [pscustomobject]@{ Status = $status; Content = $content }
}
function Token($login, $password) { ((Call "login-$($login.Split('@')[0])" POST "/api/auth/login" @{ login = $login; password = $password }).Content | ConvertFrom-Json) }
function AuthHeaders($token, $key = $null) { $h = @{ Authorization = "Bearer $($token.accessToken)" }; if ($key) { $h["Idempotency-Key"] = $key }; return $h }
function NewKey { [guid]::NewGuid().ToString() }

# --- Identificación con cuentas de Odoo
$tc = Token $cajero[0] $cajero[1]
$ta = Token $admin[0] $admin[1]
if (-not $tc.accessToken -or -not $ta.accessToken) { Write-Host "No se pudo iniciar sesión con las cuentas de $Credenciales"; Write-Output "RESUMEN inesperados=99"; return }

# Productos y métodos de pago reales de esta instancia de Odoo (los ids cambian de una computadora a otra)
$h = @{ Authorization = "Bearer $($tc.accessToken)" }
# Los productos del instalador (PROD-001, PROD-002): así no depende del orden del catálogo ni de la carga masiva.
$prods = @((Invoke-RestMethod "$Api/api/products?code=PROD-00" -Headers $h) | Where-Object { $_.unitPrice -gt 0 } | Sort-Object code | Select-Object -First 2)
$sesion = Invoke-RestMethod "$Api/api/pos/sessions/active" -Headers $h
$efectivo = ($sesion.paymentMethods | Where-Object { $_.type -eq "cash" } | Select-Object -First 1).id
$tarjeta = ($sesion.paymentMethods | Where-Object { $_.type -ne "cash" } | Select-Object -First 1).id
$lines = @($prods | ForEach-Object { @{ productId = $_.id; quantity = 1; unitPrice = $_.unitPrice } })
$p1 = $prods[0].id
Call "01-login-clave-incorrecta-401" POST "/api/auth/login" @{ login = $cajero[0]; password = "incorrecta" } | Out-Null
Call "02-sin-token-401" GET "/api/products" | Out-Null

# --- Catálogo y caja
Call "03-sesion-activa" GET "/api/pos/sessions/active" -headers (AuthHeaders $tc) | Out-Null
Call "04-productos" GET "/api/products" -headers (AuthHeaders $tc) | Out-Null
Call "05-buscar-producto" GET "/api/products?name=boli" -headers (AuthHeaders $tc) | Out-Null
Call "06-descuentos" GET "/api/discounts" -headers (AuthHeaders $tc) | Out-Null

# --- Ventas del cajero: efectivo con cambio, Consumidor Final; reenvío idempotente
$k1 = NewKey
$s1 = (Call "07-cajero-venta-efectivo-50-201" POST "/api/sales" @{ paymentMethodId = $efectivo; cashReceived = 50; lines = $lines } (AuthHeaders $tc $k1)).Content | ConvertFrom-Json
Call "08-reenvio-misma-clave-200" POST "/api/sales" @{ paymentMethodId = $efectivo; cashReceived = 50; lines = $lines } (AuthHeaders $tc $k1) | Out-Null

# --- Cliente ecuatoriano
Call "09-buscar-cliente-cedula-200" GET "/api/customers/1710034065" -headers (AuthHeaders $tc) | Out-Null
Call "10-buscar-cedula-invalida-400" GET "/api/customers/1710034064" -headers (AuthHeaders $tc) | Out-Null
Call "11-buscar-cliente-inexistente-404" GET "/api/customers/1804567897" -headers (AuthHeaders $tc) | Out-Null
$cliente = @{ identificationType = "cedula"; identification = "0926687856"; name = "María López"; email = "maria.lopez@example.com" }
Call "12-cajero-venta-con-cedula-201" POST "/api/sales" @{ paymentMethodId = $efectivo; cashReceived = 30; lines = $lines; customer = $cliente } (AuthHeaders $tc (NewKey)) | Out-Null

# --- Validaciones
Call "13-efectivo-insuficiente-400" POST "/api/sales" @{ paymentMethodId = $efectivo; cashReceived = 20; lines = $lines } (AuthHeaders $tc (NewKey)) | Out-Null
Call "14-cedula-invalida-400" POST "/api/sales" @{ paymentMethodId = $efectivo; lines = $lines; customer = @{ identification = "1710034064"; name = "X" } } (AuthHeaders $tc (NewKey)) | Out-Null
Call "15-descuento-no-autorizado-400" POST "/api/sales" @{ paymentMethodId = $efectivo; discountCode = "REGALO100"; lines = $lines } (AuthHeaders $tc (NewKey)) | Out-Null
Call "04b-stock-en-vivo-200" GET "/api/products/stock?ids=$($prods[0].id),$($prods[1].id)" -headers (AuthHeaders $tc) | Out-Null
Call "04c-stock-ids-invalidos-400" GET "/api/products/stock?ids=abc" -headers (AuthHeaders $tc) | Out-Null
# Stock: pedir una unidad más de las que hay en Odoo se rechaza (solo si el producto controla inventario).
$conStock = $prods | Where-Object { $_.tracksStock } | Select-Object -First 1
if ($conStock) { Call "16b-stock-insuficiente-400" POST "/api/sales" @{ paymentMethodId = $efectivo; cashReceived = 99999; lines = @(@{ productId = $conStock.id; quantity = [int]$conStock.quantityAvailable + 1 }) } (AuthHeaders $tc (NewKey)) | Out-Null }
Call "16-cantidad-cero-400" POST "/api/sales" @{ paymentMethodId = $efectivo; lines = @(@{ productId = $p1; quantity = 0 }) } (AuthHeaders $tc (NewKey)) | Out-Null

# --- Roles
$sa = (Call "17-admin-venta-tarjeta-201" POST "/api/sales" @{ paymentMethodId = $tarjeta; lines = $lines } (AuthHeaders $ta (NewKey))).Content | ConvertFrom-Json
Call "18-cajero-historial-solo-suyas" GET "/api/sales?page=1&pageSize=10" -headers (AuthHeaders $tc) | Out-Null
Call "19-admin-historial-todas" GET "/api/sales?page=1&pageSize=10" -headers (AuthHeaders $ta) | Out-Null
if ($sa.orderId) { Call "20-cajero-detalle-venta-ajena-403" GET "/api/sales/$($sa.orderId)" -headers (AuthHeaders $tc) | Out-Null }
if ($s1.orderId) { Call "21-admin-detalle-venta-del-cajero-200" GET "/api/sales/$($s1.orderId)" -headers (AuthHeaders $ta) | Out-Null }
Call "22-cajero-lista-cajeros-403" GET "/api/cashiers" -headers (AuthHeaders $tc) | Out-Null
Call "23-admin-lista-cajeros-200" GET "/api/cashiers" -headers (AuthHeaders $ta) | Out-Null

# --- Documento OpenAPI (Swagger) para el repositorio
if (-not $SinOpenApi) { try { Invoke-WebRequest "$Api/swagger/v1/swagger.json" -UseBasicParsing -OutFile (Join-Path $root "docs\openapi.json"); Write-Host "OpenAPI exportado a docs\openapi.json" } catch { Write-Host "No se pudo exportar OpenAPI: $($_.Exception.Message)" } }
Write-Host "Listo. Evidencias en $out"
Write-Output "RESUMEN inesperados=$($script:inesperados)"

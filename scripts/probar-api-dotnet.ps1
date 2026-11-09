# Prueba de punta a punta: API .NET -> Odoo. Guarda evidencias en docs\evidencias\api-dotnet
param([string]$Api = "http://localhost:5080")
$out = Join-Path $PSScriptRoot "..\docs\evidencias\api-dotnet"
New-Item -ItemType Directory -Force -Path $out | Out-Null
$pwd = (Get-Content "$HOME\Desktop\posodoo-cajero.txt" | Select-Object -Last 1).Trim()

function Call($id, $method, $path, $body = $null, $headers = @{}) {
  $json = if ($body) { $body | ConvertTo-Json -Depth 10 -Compress } else { $null }
  try {
    $r = Invoke-WebRequest -Uri "$Api$path" -Method $method -Headers $headers -ContentType "application/json; charset=utf-8" -Body $json -UseBasicParsing
    $status = [int]$r.StatusCode; $content = $r.Content
  } catch {
    $resp = $_.Exception.Response
    if ($resp) { $status = [int]$resp.StatusCode; $content = $_.ErrorDetails.Message; if (-not $content) { try { $content = (New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } catch { } } } else { $status = 0; $content = $_.Exception.Message }
  }
  # Nunca guardar contraseñas ni tokens en las evidencias
  $safeBody = $body
  if ($body -is [hashtable] -and $body.ContainsKey("password")) { $safeBody = $body.Clone(); $safeBody["password"] = "***" }
  if ($content) { $content = $content -replace '"accessToken":"[^"]+"', '"accessToken":"***"' }
  $safeHeaders = @{}; foreach ($k in $headers.Keys) { $safeHeaders[$k] = if ($k -eq "Authorization") { "Bearer ***" } else { $headers[$k] } }
  [ordered]@{ prueba = $id; request = [ordered]@{ method = $method; url = "$Api$path"; headers = $safeHeaders; body = $safeBody }; status = $status; response = $content } |
    ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 (Join-Path $out "$id.json")
  Write-Host ("{0,-36} HTTP {1}" -f $id, $status)
  return $content
}

$loginResp = Invoke-RestMethod -Uri "$Api/api/auth/login" -Method Post -ContentType "application/json" -Body (@{ userName = "cajero"; password = $pwd } | ConvertTo-Json)
Call "01-login" POST "/api/auth/login" @{ userName = "cajero"; password = $pwd } | Out-Null
$login = $loginResp
$auth = @{ Authorization = "Bearer $($login.accessToken)" }
Call "02-sin-token-401" GET "/api/products" | Out-Null
Call "03-sesion-activa" GET "/api/pos/sessions/active" -headers $auth | Out-Null
Call "04-productos" GET "/api/products" -headers $auth | Out-Null
Call "05-buscar-producto" GET "/api/products?search=boli" -headers $auth | Out-Null
Call "06-descuentos" GET "/api/discounts" -headers $auth | Out-Null

$key = [guid]::NewGuid().ToString()
$sale = @{ paymentMethodId = 1; discountCode = "NINGUNO"; lines = @(@{ productId = 3; quantity = 1; unitPrice = 10 }, @{ productId = 4; quantity = 1; unitPrice = 15 }) }
$h = $auth.Clone(); $h["Idempotency-Key"] = $key
$created = (Call "07-registrar-venta-201" POST "/api/sales" $sale $h) | ConvertFrom-Json -ErrorAction SilentlyContinue
Call "08-reenvio-misma-clave-200" POST "/api/sales" $sale $h | Out-Null

$bad = @{ paymentMethodId = 1; discountCode = "REGALO100"; lines = @(@{ productId = 3; quantity = 1 }) }
$h2 = $auth.Clone(); $h2["Idempotency-Key"] = [guid]::NewGuid().ToString()
Call "09-descuento-no-autorizado-400" POST "/api/sales" $bad $h2 | Out-Null
$zero = @{ paymentMethodId = 1; lines = @(@{ productId = 3; quantity = 0 }) }
$h3 = $auth.Clone(); $h3["Idempotency-Key"] = [guid]::NewGuid().ToString()
Call "10-cantidad-cero-400" POST "/api/sales" $zero $h3 | Out-Null
$fee = @{ paymentMethodId = 1; lines = @(@{ productId = 2; quantity = 1 }) }
$h4 = $auth.Clone(); $h4["Idempotency-Key"] = [guid]::NewGuid().ToString()
Call "11-producto-no-vendible-400" POST "/api/sales" $fee $h4 | Out-Null

Call "12-historial" GET "/api/sales?page=1&pageSize=5" -headers $auth | Out-Null
if ($created.orderId) { Call "13-detalle-venta" GET "/api/sales/$($created.orderId)" -headers $auth | Out-Null }
Write-Host "Listo. Evidencias en docs\evidencias\api-dotnet"

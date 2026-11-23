# Pruebas de lectura (Bloque A) contra Odoo 20 JSON-2.
# La API key se lee de un archivo local FUERA del repositorio y nunca se imprime.
param(
  [string]$KeyFile = "",
  [string]$BaseUrl = "http://localhost:8069",
  [string]$Db = "pos_odoo"
)
$ErrorActionPreference = "Stop"
if (-not $KeyFile) {
  $cands = @("$HOME\Desktop\odoo-api-key.txt", "$HOME\OneDrive\Desktop\odoo-api-key.txt", "$HOME\OneDrive\Escritorio\odoo-api-key.txt", "$HOME\Escritorio\odoo-api-key.txt")
  $KeyFile = $cands | Where-Object { Test-Path $_ } | Select-Object -First 1
  if (-not $KeyFile) {
    $found = Get-ChildItem "$HOME\Desktop", "$HOME\OneDrive" -Filter "*api*key*.txt" -Recurse -Depth 2 -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { $KeyFile = $found.FullName }
  }
}
if (-not $KeyFile -or -not (Test-Path $KeyFile)) { Write-Host "[ERROR] No encuentro el archivo de la API key. Usa: -KeyFile 'ruta\archivo.txt'"; exit 1 }
$key = (Get-Content $KeyFile | Where-Object { $_.Trim() } | Select-Object -First 1).Trim()
Write-Host "API key leida de: $KeyFile (longitud $($key.Length))"

$out = Join-Path $PSScriptRoot "..\docs\evidencias\bloque-a"
New-Item -ItemType Directory -Force -Path $out | Out-Null
$headers = @{ "Authorization" = "Bearer $key"; "X-Odoo-Database" = $Db }

function Probar($id, $model, $method, $body) {
  $url = "$BaseUrl/json/2/$model/$method"
  $json = $body | ConvertTo-Json -Depth 10 -Compress
  if ($json -eq $null -or $json -eq "") { $json = "{}" }
  try {
    $r = Invoke-WebRequest -Uri $url -Method Post -Headers $headers -ContentType "application/json" -Body $json -UseBasicParsing
    $status = [int]$r.StatusCode; $content = $r.Content
  } catch {
    $resp = $_.Exception.Response
    if ($resp) {
      $status = [int]$resp.StatusCode
      try { $content = (New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } catch { $content = $_.ErrorDetails.Message }
      if (-not $content) { $content = $_.ErrorDetails.Message }
    } else { $status = 0; $content = $_.Exception.Message }
  }
  $doc = [ordered]@{ prueba = $id; fecha = (Get-Date).ToString("s"); request = [ordered]@{ method = "POST"; url = $url; headers = @{ Authorization = "Bearer ***"; "X-Odoo-Database" = $Db }; body = $body }; status = $status; response = $content }
  $doc | ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 (Join-Path $out "$id.json")
  Write-Host ("{0,-28} HTTP {1}" -f $id, $status)
}

Probar "A0-context_get" "res.users" "context_get" @{}
Probar "A1-productos-pos" "product.product" "search_read" @{ domain = @(,@("available_in_pos","=",$true)); fields = @("id","name","default_code","barcode","lst_price","taxes_id","qty_available"); limit = 20 }
Probar "A2-buscar-producto" "product.product" "search_read" @{ domain = @(@("available_in_pos","=",$true), "|", @("name","ilike","cuaderno"), @("default_code","ilike","cuaderno")); fields = @("id","name","default_code","lst_price"); limit = 20 }
Probar "A3-impuesto-iva15" "account.tax" "search_read" @{ domain = @(@("type_tax_use","=","sale"), @("amount","=",15)); fields = @("id","name","amount","amount_type","price_include") }
Probar "A4-sesion-abierta" "pos.session" "search_read" @{ domain = @(,@("state","=","opened")); fields = @("id","name","state","config_id","user_id"); limit = 5 }
Probar "A5-config-caja" "pos.config" "search_read" @{ domain = @(); fields = @("id","name","payment_method_ids","pricelist_id","current_session_id") }
Probar "A6-metodos-pago" "pos.payment.method" "search_read" @{ domain = @(); fields = @("id","name","type","journal_id") }
Write-Host "Listo. Resultados en docs\evidencias\bloque-a"

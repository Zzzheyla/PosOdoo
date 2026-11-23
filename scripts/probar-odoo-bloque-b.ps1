# Bloque B y C: registrar una venta POS real con sync_from_ui y reenviarla (idempotencia).
# Usa la misma funcion de evidencias del Bloque A. La API key nunca se imprime.
param(
  [string]$KeyFile = "$HOME\Desktop\odoo-api-key.txt",
  [string]$BaseUrl = "http://localhost:8069",
  [string]$Db = "pos_odoo",
  [int]$SessionId = 2, [int]$TaxId = 1, [int]$CashMethodId = 1,
  [int]$Prod1 = 3, [double]$Price1 = 10.00,
  [int]$Prod2 = 4, [double]$Price2 = 15.00
)
$ErrorActionPreference = "Stop"
$key = (Get-Content $KeyFile | Where-Object { $_.Trim() } | Select-Object -First 1).Trim()
$out = Join-Path $PSScriptRoot "..\docs\evidencias\bloque-b"
New-Item -ItemType Directory -Force -Path $out | Out-Null
$headers = @{ "Authorization" = "Bearer $key"; "X-Odoo-Database" = $Db }

function Probar($id, $model, $method, $body) {
  $url = "$BaseUrl/json/2/$model/$method"
  $json = $body | ConvertTo-Json -Depth 20 -Compress
  try {
    $r = Invoke-WebRequest -Uri $url -Method Post -Headers $headers -ContentType "application/json; charset=utf-8" -Body ([Text.Encoding]::UTF8.GetBytes($json)) -UseBasicParsing
    $status = [int]$r.StatusCode; $content = $r.Content
  } catch {
    $resp = $_.Exception.Response
    if ($resp) { $status = [int]$resp.StatusCode; $content = $_.ErrorDetails.Message } else { $status = 0; $content = $_.Exception.Message }
  }
  $doc = [ordered]@{ prueba = $id; fecha = (Get-Date).ToString("s"); request = [ordered]@{ method = "POST"; url = $url; headers = @{ Authorization = "Bearer ***"; "X-Odoo-Database" = $Db }; body = $body }; status = $status; response = $content }
  $doc | ConvertTo-Json -Depth 25 | Set-Content -Encoding utf8 (Join-Path $out "$id.json")
  Write-Host ("{0,-32} HTTP {1}" -f $id, $status)
  return $content
}

function Linea($prod, $price, $qty) {
  $sub = [math]::Round($price * $qty, 2); $incl = [math]::Round($sub * 1.15, 2)
  return @(0, 0, [ordered]@{ uuid = [guid]::NewGuid().ToString(); product_id = $prod; qty = $qty; price_unit = $price; discount = 0;
    price_subtotal = $sub; price_subtotal_incl = $incl; tax_ids = @(,@(6, 0, @($TaxId))) })
}

$uuid = [guid]::NewGuid().ToString()
$subtotal = $Price1 + $Price2
$tax = [math]::Round($subtotal * 0.15, 2)
$total = [math]::Round($subtotal + $tax, 2)
Write-Host "Venta uuid=$uuid  subtotal=$subtotal  iva=$tax  total=$total"

$order = [ordered]@{
  uuid = $uuid; session_id = $SessionId; partner_id = $false; state = "paid"
  lines = @((Linea $Prod1 $Price1 1), (Linea $Prod2 $Price2 1))
  payment_ids = @(,@(0, 0, [ordered]@{ uuid = [guid]::NewGuid().ToString(); payment_method_id = $CashMethodId; amount = $total }))
  amount_tax = $tax; amount_total = $total; amount_paid = $total; amount_return = 0
}
$body = @{ orders = @($order) }

Probar "B2-venta-sync_from_ui" "pos.order" "sync_from_ui" $body | Out-Null
$campos = @("id","name","pos_reference","uuid","state","session_id","amount_tax","amount_total","amount_paid","amount_return","lines","payment_ids")
Probar "B3-verificar-orden" "pos.order" "search_read" @{ domain = @(,@("uuid","=",$uuid)); fields = $campos } | Out-Null
Probar "B3-verificar-lineas" "pos.order.line" "search_read" @{ domain = @(,@("order_id.uuid","=",$uuid)); fields = @("product_id","qty","price_unit","discount","price_subtotal","price_subtotal_incl","tax_ids") } | Out-Null
Probar "C1-reenvio-mismo-uuid" "pos.order" "sync_from_ui" $body | Out-Null
Probar "C2-contar-por-uuid" "pos.order" "search_count" @{ domain = @(,@("uuid","=",$uuid)) } | Out-Null
Write-Host "Listo. Resultados en docs\evidencias\bloque-b"

# PC 1 (SERVIDOR): Odoo + PostgreSQL + API .NET, accesible desde la red.
# Ejecutar en PowerShell COMO ADMINISTRADOR (para abrir el puerto 5080 en el firewall).
$ErrorActionPreference = "Continue"
$root = Join-Path $PSScriptRoot ".."

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($isAdmin) {
  if (-not (Get-NetFirewallRule -DisplayName "PosOdoo API 5080" -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName "PosOdoo API 5080" -Direction Inbound -Protocol TCP -LocalPort 5080 -Action Allow -Profile Any | Out-Null
  }
  Write-Host "[OK] Puerto 5080 abierto en el firewall de Windows."
} else {
  Write-Host "[AVISO] No se ejecutó como administrador: no se pudo abrir el puerto 5080 en el firewall."
  Write-Host "        Cierre esta ventana, abra PowerShell con 'Ejecutar como administrador' y repita."
}

Write-Host "`n== Odoo"
docker compose -f "$root\odoo\docker-compose.yml" up -d
docker compose -f "$root\odoo\docker-compose.yml" ps --format "{{.Name}}  {{.Status}}"

Write-Host "`n== API .NET (modo red)"
& "$PSScriptRoot\iniciar-backend.ps1" -Red
Start-Sleep -Seconds 20

$ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" -and $_.InterfaceAlias -notmatch "vEthernet|WSL|Loopback|VirtualBox|VMware" }
Write-Host "`n== Direcciones de ESTA computadora (use la de la red WiFi/hotspot en la PC 2):"
foreach ($ip in $ips) {
  $ok = try { (Invoke-WebRequest "http://$($ip.IPAddress):5080/api/discounts" -UseBasicParsing -TimeoutSec 5).StatusCode } catch { [int]$_.Exception.Response.StatusCode }
  $estado = if ($ok -eq 401) { "API responde" } else { "sin respuesta ($ok)" }
  Write-Host ("   {0,-16} {1,-25} {2}" -f $ip.IPAddress, $ip.InterfaceAlias, $estado)
}
Write-Host "`nEn la PC 2 ejecute:  .\scripts\preparar-caja.ps1 -ServidorIp <una de las IP de arriba>"
Write-Host "No cierre Docker Desktop ni apague esta computadora durante la presentación."

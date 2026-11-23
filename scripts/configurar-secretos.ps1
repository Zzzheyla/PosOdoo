# Guarda los secretos del backend con dotnet user-secrets (fuera del repositorio).
# - Odoo:ApiKey      -> API key del usuario "Integración POS" de Odoo (se lee del archivo, no se imprime)
# - Auth:SecurityKey -> clave aleatoria para firmar los JWT
# Los usuarios del POS NO se configuran aquí: son las cuentas de Odoo que crea el administrador.
param([string]$KeyFile = "$HOME\Desktop\odoo-api-key.txt")
$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "..\backend\src\PosOdoo.WebApi"
function RandomText($n) { -join ((48..57)+(65..90)+(97..122) | Get-Random -Count $n | ForEach-Object {[char]$_}) }

if (-not (Test-Path $KeyFile)) { Write-Host "[ERROR] No existe $KeyFile. Genere la API key de Integración POS en Odoo y guárdela ahí."; exit 1 }
$apiKey = (Get-Content $KeyFile | Where-Object { $_.Trim() } | Select-Object -First 1).Trim()
dotnet user-secrets set "Odoo:ApiKey" $apiKey --project $proj | Out-Null

$current = dotnet user-secrets list --project $proj
if (-not ($current -match "^Auth:SecurityKey")) { dotnet user-secrets set "Auth:SecurityKey" (RandomText 48) --project $proj | Out-Null }

# Limpieza: el antiguo usuario fijo "cajero" ya no se usa.
foreach ($k in "Auth:Operators:0:UserName", "Auth:Operators:0:Password") {
  if ($current -match "^$k") { dotnet user-secrets remove $k --project $proj | Out-Null }
}

Write-Host "Secretos guardados. Claves configuradas:"
dotnet user-secrets list --project $proj | ForEach-Object { ($_ -split ' = ')[0] }

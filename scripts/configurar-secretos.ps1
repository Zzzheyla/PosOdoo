# Guarda los secretos del backend con dotnet user-secrets (fuera del repositorio).
# - Odoo:ApiKey     -> se lee del archivo de la API key (no se imprime)
# - Auth:SecurityKey -> clave aleatoria para firmar los JWT
# - Auth:Operators   -> usuario "cajero" con contraseña aleatoria, guardada en el Escritorio
param([string]$KeyFile = "$HOME\Desktop\odoo-api-key.txt", [switch]$NuevaClaveCajero)
$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "..\backend\src\PosOdoo.WebApi"
function RandomText($n) { -join ((48..57)+(65..90)+(97..122) | Get-Random -Count $n | ForEach-Object {[char]$_}) }

$apiKey = (Get-Content $KeyFile | Where-Object { $_.Trim() } | Select-Object -First 1).Trim()
dotnet user-secrets set "Odoo:ApiKey" $apiKey --project $proj | Out-Null
dotnet user-secrets set "Auth:SecurityKey" (RandomText 48) --project $proj | Out-Null

$credFile = "$HOME\Desktop\posodoo-cajero.txt"
if ((Test-Path $credFile) -and -not $NuevaClaveCajero) { $pwd = (Get-Content $credFile | Select-Object -Last 1).Trim() } else { $pwd = RandomText 12; Set-Content $credFile @("Usuario del POS: cajero", $pwd) }
dotnet user-secrets set "Auth:Operators:0:UserName" "cajero" --project $proj | Out-Null
dotnet user-secrets set "Auth:Operators:0:Password" $pwd --project $proj | Out-Null
Write-Host "Secretos guardados. Claves configuradas:"
dotnet user-secrets list --project $proj | ForEach-Object { ($_ -split ' = ')[0] }
Write-Host "Credenciales del operador en: $credFile"

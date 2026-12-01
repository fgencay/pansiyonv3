$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$localSdk = Join-Path $projectRoot '.tools/dotnet/dotnet.exe'
$dotnetCommand = if (Test-Path $localSdk) { $localSdk } else { 'dotnet' }
if (Test-Path $localSdk) {
    $env:DOTNET_ROOT = Split-Path $localSdk
    $env:DOTNET_CLI_HOME = Join-Path $projectRoot '.tools/cli'
    $env:NUGET_PACKAGES = Join-Path $projectRoot '.tools/packages'
}
Push-Location $projectRoot
try {
    & $dotnetCommand run --project Pansiyon.Web/Pansiyon.Web.csproj
    if ($LASTEXITCODE -ne 0) { throw 'Uygulama başlatılamadı. .NET 10 SDK ve paket geri yükleme durumunu kontrol edin.' }
}
finally { Pop-Location }

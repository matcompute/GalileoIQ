$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$backend = Join-Path $root 'backend'
$apiProjectRoot = Join-Path $backend 'src\GalileoIQ.Api'
$dotnet = Join-Path $root '..\..\.tools\dotnet\dotnet.exe'
$dotnet = (Resolve-Path $dotnet).Path

$env:DOTNET_CLI_HOME = Join-Path $root '.dotnet-cli'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:NUGET_PACKAGES = Join-Path $root '.nuget\packages'
$env:LIB = ''

Push-Location $backend

try {
    & $dotnet build GalileoIQ.sln -m:1
    Push-Location $apiProjectRoot

    try {
        & $dotnet run --no-build --urls http://127.0.0.1:5060
    }
    finally {
        Pop-Location
    }
}
finally {
    Pop-Location
}

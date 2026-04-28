$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$frontend = Join-Path $root 'frontend'

Push-Location $frontend

try {
    npm start
}
finally {
    Pop-Location
}

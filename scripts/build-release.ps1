[CmdletBinding()]
param([string]$Sigma = 'sigma', [switch]$Sign)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'sign.ps1')
$signing = if ($Sign) { Get-CodeSignSettings } else { $null }
$sigmaExecutable = (Get-Command $Sigma -ErrorAction Stop).Source
$releaseDirectory = Join-Path $projectRoot 'dist\release'
New-Item -ItemType Directory -Force -Path $releaseDirectory, (Join-Path $projectRoot 'build\app') | Out-Null
Push-Location $projectRoot
try {
    & $sigmaExecutable -e "INCLUDE src/player.fs ALSO C64 ' START APP-ENTRY! PREVIOUS SAVESYS build/app/c64.exe BYE"
    if ($LASTEXITCODE -ne 0) { throw 'SAVESYS failed.' }
    Copy-Item -LiteralPath 'build\app\c64.exe' -Destination $releaseDirectory -Force
    foreach ($name in @('README.md', 'LICENSE', 'VERSION')) { Copy-Item -LiteralPath $name -Destination $releaseDirectory -Force }
    Copy-Item -LiteralPath 'licenses' -Destination $releaseDirectory -Recurse -Force
    Copy-Item -LiteralPath 'docs' -Destination $releaseDirectory -Recurse -Force
    $sdl = Join-Path (Split-Path -Parent $sigmaExecutable) 'SDL3.dll'
    if (Test-Path -LiteralPath $sdl) {
        Copy-Item -LiteralPath $sdl -Destination $releaseDirectory -Force
        $sdlLicense = Join-Path (Split-Path -Parent $sigmaExecutable) 'SDL3-LICENSE.txt'
        if (Test-Path -LiteralPath $sdlLicense) { Copy-Item -LiteralPath $sdlLicense -Destination $releaseDirectory -Force }
        else { Copy-Item -LiteralPath 'licenses\SDL3.txt' -Destination (Join-Path $releaseDirectory 'SDL3-LICENSE.txt') -Force }
    }
    if ($Sign) { Invoke-CodeSign (Join-Path $releaseDirectory 'c64.exe') $signing }
    & (Join-Path $releaseDirectory 'c64.exe') --help
    if ($LASTEXITCODE -ne 0) { throw 'Standalone --help failed.' }
} finally { Pop-Location }
Write-Output (Join-Path $releaseDirectory 'c64.exe')

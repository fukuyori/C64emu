[CmdletBinding()]
param([string]$Sigma = 'sigma', [switch]$Sign)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'sign.ps1')
$version = (Get-Content -LiteralPath (Join-Path $projectRoot 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid VERSION.' }
$signing = if ($Sign) { Get-CodeSignSettings } else { $null }
$compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue
$compilerPath = if ($compiler) { $compiler.Source } else { Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe' }
if (-not (Test-Path -LiteralPath $compilerPath)) { throw 'Inno Setup 6 ISCC.exe was not found.' }
& (Join-Path $PSScriptRoot 'build-release.ps1') -Sigma $Sigma -Sign:$Sign
$parameters = @("/DAppVersion=$version")
if ($Sign) {
    $signCommand = '$q{0}$q sign /n $q{1}$q /fd SHA256 /tr {2} /td SHA256 $f' -f $signing.Tool, $signing.Subject, $signing.Timestamp
    $parameters += @("/Sc64=$signCommand", '/DEnableSigning')
}
$parameters += (Join-Path $projectRoot 'installer\c64.iss')
& $compilerPath @parameters
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }
$installer = Join-Path $projectRoot "dist\installer\c64-$version-setup.exe"
if ($Sign) {
    & $signing.Tool verify /pa $installer
    if ($LASTEXITCODE -ne 0) { throw 'Installer signature verification failed.' }
}
Write-Output $installer

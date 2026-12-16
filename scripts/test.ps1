[CmdletBinding()]
param([string]$Sigma = 'sigma', [string]$RomDirectory = 'roms')
# Runs every test in tests/ (except the harness). The ROMs must be in roms/ (not in Git).
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sigmaExecutable = (Get-Command $Sigma -ErrorAction Stop).Source
Push-Location $projectRoot
try {
    foreach ($name in 'c-64-kernal.rom', 'c-64-basic.rom', 'c-64-chargen.rom') {
        if (-not (Test-Path -LiteralPath (Join-Path $RomDirectory $name))) { throw "Missing ROM: $RomDirectory/$name" }
    }
    $failed = @()
    foreach ($test in Get-ChildItem -LiteralPath 'tests' -Filter '*.fs' | Where-Object Name -ne 'check.fs' | Sort-Object Name) {
        $output = & $sigmaExecutable "tests/$($test.Name)" 2>&1 | Out-String
        $summary = ($output -split "`n" | Where-Object { $_ -match '^passed ' } | Select-Object -Last 1)
        if ($LASTEXITCODE -ne 0) {
            $failed += $test.Name
            Write-Output "FAIL $($test.Name)"
            Write-Output $output
        } else {
            Write-Output ("ok   {0,-12} {1}" -f $test.Name, $summary.Trim())
        }
    }
    if ($failed.Count) { throw "Failed: $($failed -join ', ')" }
} finally { Pop-Location }

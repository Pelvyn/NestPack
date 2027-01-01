#Requires -Version 5.1
<#
.SYNOPSIS
    Materialize the binary assets required by NestPack.Gui from their text (base64) copies.
.DESCRIPTION
    The repository stores app.ico, app-icon.png and stub.exe as *.b64 text files so the source can
    be mirrored through text-only channels. This script decodes them when the real files are absent
    or older than the encoded copies. Generated files are ignored by git.
#>
param(
    [string]$AssetsDir = "",
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $AssetsDir) { $AssetsDir = Join-Path $root "src\NestPack.Gui\Assets" }

$map = @(
    @{ Encoded = "app.ico.b64";       Target = "app.ico" },
    @{ Encoded = "app-icon.png.b64";  Target = "app-icon.png" },
    @{ Encoded = "stub.exe.b64";      Target = "stub.exe" }
)

foreach ($entry in $map) {
    $encPath = Join-Path $AssetsDir $entry.Encoded
    $dstPath = Join-Path $AssetsDir $entry.Target
    if (-not (Test-Path -LiteralPath $encPath)) {
        throw "Missing encoded asset: $encPath"
    }
    $needsDecode = $Force -or -not (Test-Path -LiteralPath $dstPath)
    if (-not $needsDecode) {
        $srcTime = (Get-Item -LiteralPath $encPath).LastWriteTimeUtc
        $dstTime = (Get-Item -LiteralPath $dstPath).LastWriteTimeUtc
        if ($dstTime -lt $srcTime) { $needsDecode = $true }
    }
    if ($needsDecode) {
        $b64 = [System.IO.File]::ReadAllText($encPath, [System.Text.Encoding]::UTF8)
        $bytes = [System.Convert]::FromBase64String($b64)
        [System.IO.File]::WriteAllBytes($dstPath, $bytes)
        Write-Host "[assets] decoded $($entry.Target) ($($bytes.Length) bytes)"
    } else {
        Write-Host "[assets] up to date $($entry.Target)"
    }
}

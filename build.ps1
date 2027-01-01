#Requires -Version 7.0
<#
.SYNOPSIS
    Build NestPack: compile the native C++ launcher (stub) and the WinUI 3 packer UI.
.PARAMETER Configuration
    Debug (default) or Release.
.PARAMETER MinGW
    Optional path to a MinGW-w64 bin directory (containing g++.exe / gcc.exe / windres.exe).
.PARAMETER SkipStub
    Skip rebuilding the stub and reuse src/NestPack.Gui/Assets/stub.exe.
#>
param(
    [string]$Configuration = "Debug",
    [string]$MinGW = "",
    [switch]$SkipStub
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$stubDir = Join-Path $root "src\NestPack.Stub"
$guiDir = Join-Path $root "src\NestPack.Gui"

# Materialize binary assets from the text copies stored in the repository.
$prepare = Join-Path $root "tools\prepare-assets.ps1"
if (Test-Path -LiteralPath $prepare) { & $prepare }

if (-not $SkipStub) {
    if (-not $MinGW) {
        $cmd = Get-Command g++.exe -ErrorAction SilentlyContinue
        if ($cmd) {
            $MinGW = Split-Path -Parent $cmd.Source
        } else {
            $candidate = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter g++.exe -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match 'mingw64\\bin\\g\+\+\.exe$' } |
                Select-Object -First 1
            if ($candidate) { $MinGW = $candidate.DirectoryName }
        }
    }
    if (-not $MinGW -or -not (Test-Path (Join-Path $MinGW "g++.exe"))) {
        Write-Warning "MinGW-w64 was not found. Using the bundled prebuilt launcher; pass -MinGW <bin folder> to rebuild it from source."
        $SkipStub = $true
    }
}

if (-not $SkipStub) {
    $gcc = Join-Path $MinGW "gcc.exe"
    $gpp = Join-Path $MinGW "g++.exe"
    $windres = Join-Path $MinGW "windres.exe"
    $env:Path = "$MinGW;$env:Path"

    Push-Location $stubDir
    try {
        if (-not (Test-Path "miniz_tinfl.o")) {
            Write-Host "[stub] compiling miniz_tinfl.c"
            & $gcc -O2 -DWIN32 -D_WIN32 -I third_party -c third_party\miniz_tinfl.c -o miniz_tinfl.o
            if ($LASTEXITCODE -ne 0) { throw "Failed to compile miniz_tinfl.c" }
        }
        Write-Host "[stub] compiling resources"
        & $windres -I . stub.rc -O coff -o stub.res
        if ($LASTEXITCODE -ne 0) { throw "windres failed" }
        Write-Host "[stub] compiling nestpack_stub.cpp"
        & $gpp -std=c++17 -O2 -municode -mwindows -static -static-libgcc -static-libstdc++ -s `
            -DUNICODE -D_UNICODE -finput-charset=UTF-8 -I third_party `
            nestpack_stub.cpp miniz_tinfl.o stub.res -o nestpack_stub.exe `
            -lbcrypt -lgdiplus -lole32 -luuid -lshlwapi -lshell32 -luser32 -lgdi32 -ladvapi32 -ldwmapi -luxtheme
        if ($LASTEXITCODE -ne 0) { throw "g++ failed" }
        Copy-Item "nestpack_stub.exe" (Join-Path $guiDir "Assets\stub.exe") -Force
        Write-Host "[stub] built $(Get-Item nestpack_stub.exe | Select-Object -ExpandProperty Length) bytes"
    } finally {
        Pop-Location
    }
}

Write-Host "[ui] building NestPack.Gui ($Configuration, x64)"
& dotnet build (Join-Path $guiDir "NestPack.Gui.csproj") -c $Configuration -p:Platform=x64
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed" }

$out = Join-Path $guiDir "bin\x64\$Configuration\net10.0-windows10.0.19041.0\win-x64\NestPack.exe"
Write-Host "[done] $out"

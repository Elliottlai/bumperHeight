<#
.SYNOPSIS
  建置並執行全部自動測試（Slot_Inspection.Tests）。

.DESCRIPTION
  測試專案參照主程式，主程式依賴 .NET Framework 4.8 的 TestALG，所以必須用 Visual Studio 的 MSBuild 建置
  （dotnet build 會失敗，見 CLAUDE.md）。建置完成後用 dotnet test 執行。

  結束代碼：0 = 全部通過；非 0 = 建置失敗或有測試失敗。

.PARAMETER NoBuild
  不重新建置，直接執行現有的測試 dll（deploy.ps1 的關卡用這個，因為部署前已經建置過整個 solution）。

.PARAMETER Configuration
  建置組態，預設 Debug（給機台用一律 Debug，見 CLAUDE.md）。

.EXAMPLE
  .\Scripts\run_tests.ps1
#>
param(
    [switch]$NoBuild,
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent
$proj = Join-Path $repo "Slot_Inspection.Tests\Slot_Inspection.Tests.csproj"
$dll  = Join-Path $repo "Slot_Inspection.Tests\bin\$Configuration\net8.0-windows\Slot_Inspection.Tests.dll"

if (-not $NoBuild) {
    # MSBuild 的確切路徑會隨 VS 版本/安裝版（Community/Professional/Insiders）不同，每次現找，不寫死
    $msbuild = Get-ChildItem "C:\Program Files\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\MSBuild.exe" -ErrorAction SilentlyContinue |
               Sort-Object FullName | Select-Object -First 1
    if (-not $msbuild) { Write-Host "[tests] 找不到 Visual Studio 的 MSBuild.exe" -ForegroundColor Red; exit 1 }

    Write-Host "[tests] 建置測試專案（含主程式）：$($msbuild.FullName)" -ForegroundColor Cyan
    & $msbuild.FullName $proj "-p:Configuration=$Configuration" -restore -v:minimal -nologo
    if ($LASTEXITCODE -ne 0) { Write-Host "[tests] 建置失敗" -ForegroundColor Red; exit 1 }
}

if (-not (Test-Path $dll)) {
    Write-Host "[tests] 找不到測試 dll：$dll（請先建置）" -ForegroundColor Red
    exit 1
}

Write-Host "[tests] 執行測試..." -ForegroundColor Cyan
dotnet test $dll --nologo
$code = $LASTEXITCODE
if ($code -eq 0) { Write-Host "[tests] 全部通過" -ForegroundColor Green }
else             { Write-Host "[tests] 有測試失敗（結束代碼 $code）" -ForegroundColor Red }
exit $code

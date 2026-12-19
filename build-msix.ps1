# build-msix.ps1 - builds the Microsoft Store package (unsigned .msix, x64).
#
# The Store signs the package itself, so no certificate is needed: upload the .msix from
# packaging\Output\ in Partner Center (Packages). The version comes from <Version> in
# WOLManager.csproj (x.y.z -> x.y.z.0; the Store requires the 4th part to be 0).
#
# Layout: self-contained publish (folder, not single file) + AppxManifest.xml + Assets +
# LICENSE.txt + THIRD-PARTY-NOTICES.txt, then makepri (resources.pri for the scaled
# assets) and makeappx. Both tools come from the Microsoft.Windows.SDK.BuildTools NuGet
# package (restored on demand), so the Windows SDK does not have to be installed.
#
# Local test without a certificate (Developer Mode on):
#   Add-AppxPackage -Register packaging\Layout\AppxManifest.xml
#   ...test...  then  Get-AppxPackage toevi.WOLManager | Remove-AppxPackage
#
# The installer / winget build is separate: build-installer.ps1.
# Usage:  powershell -ExecutionPolicy Bypass -File .\build-msix.ps1

$ErrorActionPreference = 'Stop'

$Root     = $PSScriptRoot
$Csproj   = Join-Path $Root 'WOLManager.csproj'
$Pkg      = Join-Path $Root 'packaging'
$Layout   = Join-Path $Pkg 'Layout'
$OutDir   = Join-Path $Pkg 'Output'
$ToolsVer = '10.0.26100.4654'

# --- SDK build tools from NuGet ---
$tools = Join-Path $env:USERPROFILE ".nuget\packages\microsoft.windows.sdk.buildtools\$ToolsVer\bin\10.0.26100.0\x64"
if (-not (Test-Path (Join-Path $tools 'makeappx.exe'))) {
    Write-Host "Restoring Microsoft.Windows.SDK.BuildTools $ToolsVer ..." -ForegroundColor Cyan
    $tmp = Join-Path $env:TEMP 'wolm-sdktools'
    New-Item -ItemType Directory -Force $tmp | Out-Null
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net9.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageReference Include="Microsoft.Windows.SDK.BuildTools" Version="$ToolsVer" /></ItemGroup>
</Project>
"@ | Set-Content (Join-Path $tmp 'tools.csproj') -Encoding utf8
    dotnet restore (Join-Path $tmp 'tools.csproj') | Out-Null
    if (-not (Test-Path (Join-Path $tools 'makeappx.exe'))) { throw "makeappx.exe not found in $tools" }
}
$MakeAppx = Join-Path $tools 'makeappx.exe'
$MakePri  = Join-Path $tools 'makepri.exe'

# --- version ---
$Version = ([xml](Get-Content $Csproj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$PkgVersion = "$Version.0"
Write-Host "Version $PkgVersion" -ForegroundColor Cyan

# --- layout ---
if (Test-Path $Layout) { Remove-Item $Layout -Recurse -Force }
New-Item -ItemType Directory -Force $Layout, $OutDir | Out-Null

Write-Host '=== dotnet publish (self-contained, folder) ===' -ForegroundColor Cyan
dotnet publish $Csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $Layout
if ($LASTEXITCODE -ne 0) { throw "dotnet publish returned $LASTEXITCODE" }
Get-ChildItem $Layout -Filter *.pdb | Remove-Item

(Get-Content (Join-Path $Pkg 'AppxManifest.xml') -Raw).Replace('$VERSION$', $PkgVersion) |
    Set-Content (Join-Path $Layout 'AppxManifest.xml') -Encoding utf8
Copy-Item (Join-Path $Pkg 'Assets') (Join-Path $Layout 'Assets') -Recurse
Copy-Item (Join-Path $Root 'LICENSE') (Join-Path $Layout 'LICENSE.txt')
Copy-Item (Join-Path $Root 'THIRD-PARTY-NOTICES.txt') $Layout

Write-Host '=== makepri ===' -ForegroundColor Cyan
$priConfig = Join-Path $Pkg 'priconfig.xml'
& $MakePri createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o | Out-Null
& $MakePri new /pr $Layout /cf $priConfig /mn (Join-Path $Layout 'AppxManifest.xml') /of (Join-Path $Layout 'resources.pri') /o
if ($LASTEXITCODE -ne 0) { throw "makepri returned $LASTEXITCODE" }
Remove-Item $priConfig

Write-Host '=== makeappx ===' -ForegroundColor Cyan
$Msix = Join-Path $OutDir "WOLManager_${PkgVersion}_x64.msix"
& $MakeAppx pack /d $Layout /p $Msix /o
if ($LASTEXITCODE -ne 0) { throw "makeappx returned $LASTEXITCODE" }

Write-Host "`nDone (unsigned, for the Store): $Msix" -ForegroundColor Green
Write-Host "Local test layout: $Layout"

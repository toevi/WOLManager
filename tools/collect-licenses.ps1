# Writes THIRD-PARTY-NOTICES.txt: licenses of everything shipped inside WOL Manager besides our own code
# (LICENSE). The release is self-contained, so the .NET runtime and Windows Forms are inside the exe,
# and their MIT licenses and notices have to travel with it. The installer copies the file next to
# the exe; About -> Licenses opens it.
# Run after every .NET update:  powershell -ExecutionPolicy Bypass -File tools\collect-licenses.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$nuget = Join-Path $env:USERPROFILE '.nuget\packages'

# Runtime pack versions exactly as the win-x64 publish resolves them
dotnet restore (Join-Path $root 'WOLManager.csproj') -r win-x64 -v q | Out-Null
$assets = Get-Content (Join-Path $root 'obj\project.assets.json') -Raw
function PackVersion([string]$name) {
    $m = [regex]::Match($assets, '"name":\s*"' + [regex]::Escape($name) + '",\s*"version":\s*"\[([^,\]]+)')
    if (-not $m.Success) { throw "Runtime pack $name not found in project.assets.json" }
    return $m.Groups[1].Value
}
$core = PackVersion 'Microsoft.NETCore.App.Runtime.win-x64'
$desk = PackVersion 'Microsoft.WindowsDesktop.App.Runtime.win-x64'
$coreDir = Join-Path $nuget "microsoft.netcore.app.runtime.win-x64\$core"
$deskDir = Join-Path $nuget "microsoft.windowsdesktop.app.runtime.win-x64\$desk"

function ReadFirst([string[]]$paths) {
    foreach ($p in $paths) { if (Test-Path $p) { return (Get-Content $p -Raw).Trim() } }
    throw "None found: $($paths -join ', ')"
}

$line = '=' * 78
$sb = New-Object Text.StringBuilder
function Add([string]$t) { [void]$sb.AppendLine($t) }

Add 'WOL Manager - third-party notices'
Add ''
Add 'WOL Manager itself is licensed under the MIT License (see LICENSE.txt).'
Add 'It ships with the components below. Their licenses follow in full.'
Add ''
Add "  1. .NET runtime $core (Microsoft.NETCore.App) - MIT, .NET Foundation and Contributors"
Add "  2. Windows Forms / Windows Desktop runtime $desk (Microsoft.WindowsDesktop.App) - MIT, .NET Foundation and Contributors"
Add '  3. Third-party code included in the .NET runtime - see section 3'
Add '  4. Inno Setup (used to build the installer only) - Inno Setup License'
Add ''
Add $line
Add "1. .NET runtime $core"
Add $line
Add (ReadFirst @("$coreDir\LICENSE.TXT", "$coreDir\LICENSE"))
Add ''
Add $line
Add "2. Windows Forms / Windows Desktop runtime $desk"
Add $line
Add (ReadFirst @("$deskDir\LICENSE.TXT", "$deskDir\LICENSE"))
Add ''
Add $line
Add '3. Third-party notices of the .NET runtime'
Add $line
Add (ReadFirst @("$coreDir\THIRD-PARTY-NOTICES.TXT"))
Add ''
Add $line
Add '4. Inno Setup'
Add $line
Add 'The installer (WOLManager-Setup-*.exe) is built with Inno Setup.'
Add 'Copyright (C) 1997-2026 Jordan Russell. Portions Copyright (C) 2000-2026 Martijn Laan.'
Add 'https://jrsoftware.org/isinfo.php - license: https://jrsoftware.org/files/is/license.txt'

$out = Join-Path $root 'THIRD-PARTY-NOTICES.txt'
[IO.File]::WriteAllText($out, $sb.ToString().Replace("`r`n", "`n"), (New-Object Text.UTF8Encoding($false)))
Write-Host "Written $out (.NET $core, Windows Desktop $desk)"

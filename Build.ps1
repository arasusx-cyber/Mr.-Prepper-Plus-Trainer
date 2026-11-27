param([string]$GamePath = (Join-Path $PSScriptRoot '..'), [switch]$BuildOnly, [switch]$UsePrebuilt)
$ErrorActionPreference = 'Stop'
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
$data = @(Get-ChildItem -LiteralPath $GamePath -Directory | Where-Object {
    Test-Path -LiteralPath (Join-Path $_.FullName 'Managed\Assembly-CSharp.dll')
})
if ($data.Count -ne 1) { throw 'Cannot identify a unique game Data folder. Pass -GamePath with the Mr. Prepper installation folder.' }
$managed = Join-Path $data[0].FullName 'Managed'
$gameAssembly = Join-Path $managed 'Assembly-CSharp.dll'
$symbols = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($gameAssembly))
if (!$symbols.Contains('PrepperStatus') -or !$symbols.Contains('ItemsManager')) {
    throw 'This Assembly-CSharp.dll does not contain the expected Mr. Prepper types. Installation cancelled.'
}
$core = Join-Path $GamePath 'BepInEx\core'
$references = @((Join-Path $core 'BepInEx.dll'), (Join-Path $core '0Harmony.dll'))
foreach ($name in @('UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.IMGUIModule.dll', 'UnityEngine.InputLegacyModule.dll')) {
    $references += Join-Path $managed $name
}
foreach ($reference in $references) { if (!(Test-Path -LiteralPath $reference)) { throw "Missing dependency: $reference" } }
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -ne 10) { throw 'Incomplete source package: unexpected number of C# files in src.' }
$outputDirectory = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$output = Join-Path $outputDirectory 'MrPrepperPlus.dll'
if ($UsePrebuilt) {
    $expectedGameHash = '6518fce1cdc9d9c97d8ddfce4341da20e8c94ca6b2e11f0b99c0cbbb10b6bf15'
    if ((Get-FileHash -LiteralPath $gameAssembly -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expectedGameHash) {
        throw 'The game library differs from the inspected revision. Send the new Assembly-CSharp.dll before using this prebuilt update.'
    }
    if (!(Test-Path -LiteralPath $output)) { throw 'Prebuilt build\MrPrepperPlus.dll is missing.' }
} else {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $framework 'csc.exe'
    if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    if (!(Test-Path -LiteralPath $csc)) { throw 'The .NET Framework 4.x C# compiler is missing.' }
    $compilerArguments = @('/nologo', '/target:library', '/platform:anycpu', '/optimize+', '/codepage:65001', "/out:$output", '/reference:System.Core.dll')
    $compilerArguments += @($references | ForEach-Object { "/reference:$_" })
    $compilerArguments += $sources
    & $csc @compilerArguments
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed. Installed files were not changed.' }
}
if ($BuildOnly) { Write-Host "Built: $output"; return }
$plugins = Join-Path $GamePath 'BepInEx\plugins'
New-Item -ItemType Directory -Force -Path $plugins | Out-Null
$destination = Join-Path $plugins 'MrPrepperPlus.dll'
$oldCopies = @(Get-ChildItem -LiteralPath $plugins -Filter 'MrPrepperPlus*.dll' -File -Recurse)
$backupDirectory = Join-Path (Join-Path $GamePath 'BepInEx\MrPrepperPlusInstallBackups') ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
if ($oldCopies.Count -gt 0) {
    New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
    $index = 0
    foreach ($old in $oldCopies) {
        Copy-Item -LiteralPath $old.FullName -Destination (Join-Path $backupDirectory ("$index-" + $old.Name))
        $index++
    }
}
$renamed = @()
$temporary = Join-Path $plugins ('MrPrepperPlus-' + [Guid]::NewGuid().ToString('N') + '.tmp')
try {
    Copy-Item -LiteralPath $output -Destination $temporary
    foreach ($old in $oldCopies) {
        if ($old.FullName -ne $destination) {
            $disabledPath = $old.FullName + '.disabled-' + [Guid]::NewGuid().ToString('N').Substring(0, 6)
            Move-Item -LiteralPath $old.FullName -Destination $disabledPath
            $renamed += [pscustomobject]@{ Original = $old.FullName; Disabled = $disabledPath }
        }
    }
    if (Test-Path -LiteralPath $destination) {
        New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
        $replaceBackup = Join-Path $backupDirectory 'replaced-MrPrepperPlus.dll'
        # Windows PowerShell can convert $null to an empty string for a String parameter.
        # Give Replace a real backup path so argument binding is unambiguous.
        [IO.File]::Replace([string]$temporary, [string]$destination, [string]$replaceBackup)
    } else {
        [IO.File]::Move([string]$temporary, [string]$destination)
    }
} catch {
    $installError = $_
    foreach ($entry in $renamed) {
        try { Move-Item -LiteralPath $entry.Disabled -Destination $entry.Original -Force }
        catch { Write-Warning "Could not restore $($entry.Original). Its backup is in $backupDirectory" }
    }
    throw $installError
} finally {
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
Write-Host "Installed MrPrepperPlus 0.6.2: $destination"
if ($oldCopies.Count -gt 0) { Write-Host "Previous DLL backups: $backupDirectory" }
Write-Host 'F7 = menu; F12 = disable all and clear saved selection. Selected options resume after loading a save.'

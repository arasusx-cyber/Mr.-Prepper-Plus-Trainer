param([string]$GamePath = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
$data = @(Get-ChildItem -LiteralPath $GamePath -Directory | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'Managed\Assembly-CSharp.dll') })
if ($data.Count -ne 1) { throw 'Pass the Mr. Prepper installation folder with -GamePath.' }
$assembly = Join-Path $data[0].FullName 'Managed\Assembly-CSharp.dll'
$symbols = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($assembly))
if (!$symbols.Contains('PrepperStatus')) { throw 'This does not appear to be the Mr. Prepper Assembly-CSharp.dll.' }
$name = 'MrPrepper-dane-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 6)
$folder = Join-Path $PSScriptRoot $name
New-Item -ItemType Directory -Path $folder | Out-Null
Copy-Item -LiteralPath $assembly -Destination (Join-Path $folder 'Assembly-CSharp.dll')
$log = Join-Path $GamePath 'BepInEx\LogOutput.log'
if (Test-Path -LiteralPath $log) { Copy-Item -LiteralPath $log -Destination (Join-Path $folder 'LogOutput.log') }
$facts = @(
    'MrPrepperPlus 0.6.5 compatibility input',
    ('Assembly SHA256: ' + (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant()),
    'Contains the game code library and optional BepInEx log; no saves are collected.',
    'Review the log before sharing: it may contain local paths and plugin names.'
)
$facts | Set-Content -LiteralPath (Join-Path $folder 'INFO.txt') -Encoding UTF8
$zip = $folder + '.zip'
Compress-Archive -LiteralPath $folder -DestinationPath $zip
Write-Host "Prepared locally: $zip"
Write-Host 'Nothing was uploaded. This input is needed to verify anti-faint and instant completion.'

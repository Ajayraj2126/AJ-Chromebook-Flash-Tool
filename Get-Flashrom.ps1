param([string]$Destination = (Join-Path $PSScriptRoot 'backend'))
$ErrorActionPreference = 'Stop'
$hash = 'a431a4d08094fe9f0b2b72369f86fa26b5598b3f1f79e5439e8f95098734185f'
$url = 'https://raw.githubusercontent.com/therealdreg/flashrom_build_windows_x64/main/flashrom.exe'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$tmp = Join-Path $Destination ([guid]::NewGuid().ToString() + '.download')
try {
    Invoke-WebRequest -Uri $url -OutFile $tmp -UseBasicParsing
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $tmp).Hash -ne $hash) { throw 'Flashrom checksum mismatch. No executable installed.' }
    Move-Item -LiteralPath $tmp -Destination (Join-Path $Destination 'flashrom.exe') -Force
    Write-Host 'Flashrom installed; SHA256 matches upstream published checksum.'
} finally { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force } }

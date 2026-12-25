$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
dotnet publish AJFlash.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

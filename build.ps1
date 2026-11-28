[CmdletBinding()]
param(
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'src\AutoLogin\AutoLogin.csproj'
$output = Join-Path (Split-Path -Parent $root) 'release'
New-Item -ItemType Directory -Force -Path $output | Out-Null

$arguments = @(
    'publish', $project,
    '-c', 'Release',
    '-r', 'win-x64',
    '-o', $output,
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:DebugType=none'
)

if ($FrameworkDependent) {
    $arguments += @('--self-contained', 'false')
} else {
    $arguments += @('--self-contained', 'true', '-p:EnableCompressionInSingleFile=true')
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed: $LASTEXITCODE"
}

$exe = Join-Path $output 'AutoLogin.exe'
Get-Item $exe | Format-List FullName, Length, LastWriteTime

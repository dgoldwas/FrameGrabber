param(
    [string]$FfmpegExe,
    [string]$FfprobeExe
)

$ErrorActionPreference = 'Stop'
# The repository root; this script lives in scripts\.
$root = Split-Path -Parent $PSScriptRoot
$project = $root
. (Join-Path $PSScriptRoot 'version-format.ps1')
if (-not $FfmpegExe) {
    $FfmpegExe = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
}
if (-not $FfprobeExe) {
    $FfprobeExe = (Get-Command ffprobe.exe -ErrorAction Stop).Source
}
foreach ($tool in @($FfmpegExe, $FfprobeExe)) {
    if (-not (Test-Path -LiteralPath $tool -PathType Leaf)) {
        throw "Tool not found: $tool"
    }
}

# Clean needs restore data for win-x64, which a plain build or run doesn't create.
dotnet restore (Join-Path $project 'src\FrameGrabber.csproj') -r win-x64 -v:quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
dotnet clean (Join-Path $project 'src\FrameGrabber.csproj') -c Release -r win-x64 -v:quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet clean failed with exit code $LASTEXITCODE" }

$staging = Join-Path $project 'obj\portable-tools'
New-Item -ItemType Directory -Path $staging -Force | Out-Null
Copy-Item -LiteralPath $FfmpegExe -Destination (Join-Path $staging 'ffmpeg.exe') -Force
Copy-Item -LiteralPath $FfprobeExe -Destination (Join-Path $staging 'ffprobe.exe') -Force

Push-Location $project
try {
    $version = (dotnet msbuild src\FrameGrabber.csproj -getProperty:Version).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $version) { throw 'Could not read the project version' }
    Assert-BuildVersion $version @(& git tag --list)
    $publishDirectory = 'obj/personal-publish'
    dotnet publish src\FrameGrabber.csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none `
        -p:FfmpegExe=$staging\ffmpeg.exe `
        -p:FfprobeExe=$staging\ffprobe.exe `
        -o $publishDirectory
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
    $releaseDirectory = Join-Path $project 'personal-release'
    New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null
    $destination = Join-Path $releaseDirectory "FrameGrabber-v$version-personal.exe"
    Copy-Item -LiteralPath (Join-Path $project "$publishDirectory/FrameGrabber.exe") -Destination $destination -Force
    # The build is done by now, so a problem here is only a warning.
    try { & (Join-Path $PSScriptRoot 'prune-installers.ps1') -JustBuilt $destination }
    catch { Write-Warning "Old builds were not removed: $($_.Exception.Message)" }
    Get-Item -LiteralPath $destination | Select-Object FullName, Length
}
finally {
    Pop-Location
}

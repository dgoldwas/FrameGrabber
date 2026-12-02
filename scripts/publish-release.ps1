$ErrorActionPreference = 'Stop'
# The repository root; this script lives in scripts\.
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    # Clean needs restore data for win-x64, which a plain build or run doesn't create.
    dotnet restore src\FrameGrabber.csproj -r win-x64 -v:quiet
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
    dotnet clean src\FrameGrabber.csproj -c Release -r win-x64 -v:quiet
    if ($LASTEXITCODE -ne 0) { throw "dotnet clean failed with exit code $LASTEXITCODE" }
    dotnet publish src\FrameGrabber.csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none `
        -o dist/release
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
    Get-Item 'dist/release/FrameGrabber.exe' | Select-Object FullName, Length
}
finally {
    Pop-Location
}

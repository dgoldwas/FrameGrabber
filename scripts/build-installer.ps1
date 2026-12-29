param(
  [string]$Compiler = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
  # Installs the new Setup.exe into Program Files after building it.
  [switch]$Install,
  # Publishes the Setup.exe as GitHub release v<version>, which installed copies offer as an update.
  [switch]$Release
)
$ErrorActionPreference = 'Stop'
# The repository root; this script lives in scripts\.
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'version-format.ps1')
if (!(Test-Path -LiteralPath $Compiler)) { throw "Inno Setup compiler not found: $Compiler" }
if ($Release -and (& git -C $root status --porcelain)) { throw 'Commit your changes before releasing, so the release tag matches the build.' }

# The FFmpeg build shared by installed Warm Butter apps, in Program Files\WarmButter\_Common\FFmpeg\<build>.
# Every app installs the same files, so the archive, its hash and FFmpeg-BUILD.txt must match the other apps exactly.
$ffmpegRelease = 'autobuild-2026-10-27-18-38'
$ffmpegArchive = 'ffmpeg-n9.0.2-36-g6882969ce9-win64-gpl-shared-9.0.zip'
$ffmpegSha256 = 'DBFEF481021A393424C9BD4E588C8D568F0EBBA780C01C63DFCB87C87BE901C7'

# Returns a folder holding exactly the files the installer puts in the shared FFmpeg folder.
function Get-SharedFfmpeg {
  $build = (Select-String -LiteralPath (Join-Path $root 'src\MediaTools.cs') -Pattern 'SharedFfmpegBuild = "([^"]+)"').Matches[0].Groups[1].Value
  if (!(Select-String -LiteralPath (Join-Path $root 'installer\FrameGrabber.iss') -SimpleMatch "#define FfmpegBuild ""$build""")) {
    throw 'installer\FrameGrabber.iss and MediaTools.cs name different FFmpeg builds.'
  }
  $cache = Join-Path $root "artifacts\.cache\ffmpeg-$ffmpegRelease"
  $zip = Join-Path $cache $ffmpegArchive
  New-Item -ItemType Directory -Path $cache -Force | Out-Null
  if (!(Test-Path -LiteralPath $zip)) {
    $url = "https://github.com/dgoldwas/ffmpeg-builds/releases/download/$([IO.Path]::GetFileNameWithoutExtension($ffmpegArchive))/$ffmpegArchive"
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -OutFile "$zip.part" -UseBasicParsing
    Move-Item -LiteralPath "$zip.part" -Destination $zip -Force
  }
  $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
  if ($hash -ne $ffmpegSha256) { throw "$zip has SHA-256 $hash, expected $ffmpegSha256. Delete it and build again." }

  $extract = Join-Path $root 'obj\ffmpeg-extract'
  $stage = Join-Path $root 'obj\shared-ffmpeg'
  foreach ($folder in $extract, $stage) { if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force } }
  Expand-Archive -LiteralPath $zip -DestinationPath $extract
  $root = Join-Path $extract ([IO.Path]::GetFileNameWithoutExtension($ffmpegArchive))
  New-Item -ItemType Directory -Path $stage | Out-Null
  Copy-Item -LiteralPath (Join-Path $root 'bin\ffmpeg.exe'), (Join-Path $root 'bin\ffprobe.exe') -Destination $stage
  Get-ChildItem -LiteralPath (Join-Path $root 'bin') -Filter *.dll | Copy-Item -Destination $stage
  Copy-Item -LiteralPath (Join-Path $root 'LICENSE.txt') -Destination (Join-Path $stage 'FFmpeg-LICENSE.txt')
  $buildText = "Build source: https://github.com/dgoldwas/ffmpeg-builds/releases/tag/$([IO.Path]::GetFileNameWithoutExtension($ffmpegArchive))`r`n" +
    "FFmpeg archive: $ffmpegArchive (SHA-256 $($ffmpegSha256.ToLowerInvariant()))`r`n" +
    "This is a GPL build of FFmpeg (it includes libx264). See FFmpeg-LICENSE.txt and https://ffmpeg.org/legal.html.`r`n"
  [IO.File]::WriteAllText((Join-Path $stage 'FFmpeg-BUILD.txt'), $buildText, (New-Object Text.UTF8Encoding $false))
  Remove-Item -LiteralPath $extract -Recurse -Force
  $stage
}

Push-Location $root
try {
  $version = (dotnet msbuild src\FrameGrabber.csproj -getProperty:Version).Trim()
  if ($LASTEXITCODE -ne 0) { throw 'Could not read the project version.' }
  if ($Release) {
    # Ask GitHub rather than this clone, which may not have the day's latest tags.
    $tags = @(& git ls-remote --tags --refs https://github.com/dgoldwas/FrameGrabber.git)
    if ($LASTEXITCODE -ne 0) { throw 'Could not read the released versions from GitHub.' }
    Assert-ReleaseVersion $version @($tags -replace '^.*refs/tags/')
  }
  else { Assert-BuildVersion $version @(& git tag --list) }
  $payload = Join-Path $root 'obj\installer-payload'
  dotnet restore src\FrameGrabber.csproj -r win-x64 -v:quiet
  if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
  dotnet clean src\FrameGrabber.csproj -c Release -r win-x64 -v:quiet
  if ($LASTEXITCODE -ne 0) { throw "dotnet clean failed with exit code $LASTEXITCODE" }
  if (Test-Path -LiteralPath $payload) { Remove-Item -LiteralPath $payload -Recurse -Force }
  # Framework-dependent: installed copies share the machine-wide .NET 8 Desktop Runtime, which Setup installs when it
  # is missing. Portable builds (publish-release.ps1, publish-portable.ps1) stay self-contained.
  dotnet publish src\FrameGrabber.csproj -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true `
    -p:DebugType=none `
    -o $payload
  if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
  $unexpected = Get-ChildItem -LiteralPath $payload | Where-Object Name -ne 'FrameGrabber.exe'
  if ($unexpected) { throw "Unexpected files in the installer payload: $($unexpected.Name -join ', ')" }
  $ffmpeg = Get-SharedFfmpeg
  & $Compiler "/DAppVersion=$version" "/DPayloadRoot=$payload" "/DFfmpegRoot=$ffmpeg" (Join-Path $root 'installer\FrameGrabber.iss')
  if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
}
finally {
  Pop-Location
}
$setup = Join-Path $root "artifacts\FrameGrabber-$version-Setup.exe"
Write-Output "Built $setup (SHA-256 $((Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash))."

if ($Install) {
  # Setup elevates through UAC and closes a running FrameGrabber itself.
  $process = Start-Process -FilePath $setup -ArgumentList '/SILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/CLOSEAPPLICATIONS' -Verb RunAs -Wait -PassThru
  if ($process.ExitCode -ne 0) { throw "Setup exited with code $($process.ExitCode)." }
  $installed = Join-Path $env:ProgramFiles 'WarmButter\FrameGrabber\FrameGrabber.exe'
  if ((Get-Item -LiteralPath $installed).VersionInfo.ProductVersion -ne $version) { throw "Installed FrameGrabber.exe does not report version $version." }
  Write-Output "Installed FrameGrabber $version to $(Split-Path $installed)."
}

if ($Release) {
  $tag = "v$version"
  $notes = "FrameGrabber $version. Install with the Setup.exe below; installed copies offer this release from Help > Update. Setup installs the Microsoft .NET 8 Desktop Runtime if it is missing and the FFmpeg build shared by Warm Butter apps (Program Files\WarmButter\_Common\FFmpeg)."
  # Tag the commit that was built, not whatever the default branch points at.
  $commit = (& git -C $root rev-parse HEAD).Trim()
  & gh release create $tag $setup --repo dgoldwas/FrameGrabber --target $commit --title "FrameGrabber $version" --notes $notes
  if ($LASTEXITCODE -ne 0) { throw "Creating GitHub release $tag failed." }
  Write-Output "Released $tag."
}

# Keep only the newest installer on disk. The build, and any release, is done by now, so a problem here is only a warning.
try { & (Join-Path $PSScriptRoot 'prune-installers.ps1') -JustBuilt $setup }
catch { Write-Warning "Old installers were not removed: $($_.Exception.Message)" }

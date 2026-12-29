# The version rule for new releases, dot-sourced by the build scripts: YYYY.MM.DD.#, where # counts that day's releases from
# 1 without zero padding. Releases up to 2026.12.28 left # off the first release of a day; those versions stay valid as history.

function Test-NewVersionFormat([string]$Version) {
  if ($Version -cnotmatch '^([0-9]{4}\.[0-9]{2}\.[0-9]{2})\.[1-9][0-9]*$') { return $false }
  $date = [datetime]::MinValue
  [datetime]::TryParseExact($Matches[1], 'yyyy.MM.dd', [Globalization.CultureInfo]::InvariantCulture, 'None', [ref]$date)
}

# The version that follows the releases already tagged for a day. Counting goes on from a padded number (.01 is followed by
# .2), and from .1 after a release that had no number.
function Get-NextVersion([string]$Day, [string[]]$Tags) {
  $last = 0
  foreach ($tag in $Tags) {
    if ($tag -match "^v?$([regex]::Escape($Day))\.([0-9]+)$") { $last = [Math]::Max($last, [int]$Matches[1]) }
  }
  "$Day.$($last + 1)"
}

# Stops unless $Version is in the new format. A version that is already released can be built again, whatever its format.
function Assert-BuildVersion([string]$Version, [string[]]$Tags) {
  if ((Test-NewVersionFormat $Version) -or ($Version -and $Tags -contains "v$Version")) { return }
  throw "Version '$Version' must be YYYY.MM.DD.#, where # is the release count for that day from 1, without zero padding (such as 2026.12.29.1). Set <Version> in src\FrameGrabber.csproj."
}

# Stops unless $Version can be the next release for its day.
function Assert-ReleaseVersion([string]$Version, [string[]]$Tags) {
  Assert-BuildVersion $Version @()
  $next = Get-NextVersion ($Version -replace '\.[0-9]+$') $Tags
  if ($Version -ne $next) { throw "Version $Version is not the next release for that day: it should be $next. Set <Version> in src\FrameGrabber.csproj." }
}

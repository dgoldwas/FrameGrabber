# Agent notes

## Spelling

Use American spelling everywhere: interface text, messages, the README and docs, the changelog, comments and new code (color, favorite, catalog, license, organize, recognize, center, gray, canceled, behavior). Don't rename existing identifiers, settings keys, file names, database fields or command-line options just to change their spelling, because saved data and scripts depend on them; if one has to change, keep the old name working.

## Versions

Versions are `YYYY.MM.DD.#`, where `#` is the release count for that day, starting at 1 without zero padding (`2026.12.29.1`, then `.2`, ... `.10`). The first release of a day is `.1`; if a day already has a padded release, keep counting (`.01` is followed by `.2`). Tags are `v<version>`. Don't rename earlier releases, tags, installers or version log headings that don't follow this. `scripts/version-format.ps1` holds the rule for the build scripts.

## Install files

Keep only the newest build of each install file on disk. `scripts/prune-installers.ps1` removes older Setup files from `artifacts` and personal builds from `personal-release` after each successful build; preview it with `-WhatIf`. When adding a new kind of versioned build output, add it to that script. Published GitHub releases are separate and stay.

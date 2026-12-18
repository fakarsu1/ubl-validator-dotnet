#!/usr/bin/env bash
# Prints the published version that `dotnet pack` compares the public API with: the newest release tag
# (vX.Y.Z), or, when building a release, the newest release tag below it. Prints nothing when there is none.
#
#   scripts/package-baseline.sh          # any other build
#   scripts/package-baseline.sh v0.2.0   # release build of v0.2.0
#
# Every release tag is a published package, so tagging a release moves the baseline with no further change.
# Pre-release tags (v1.0.0-beta) are skipped. Needs the tags: check out with fetch-depth: 0.
set -euo pipefail

current="${1:-}"
current="${current#v}"

git tag --list 'v*' \
  | sed 's/^v//' \
  | { grep -E '^[0-9]+\.[0-9]+\.[0-9]+$' || true; } \
  | sort -V \
  | { if [ -n "$current" ]; then awk -v c="$current" '$0 == c { exit } { print }'; else cat; fi; } \
  | tail -n 1

#!/usr/bin/env bash
# Fails when a commit in the range credits anyone but the allowed author: another author, or a message with a
# Co-authored-by or Claude-Session trailer, a "Generated with Claude Code" line or noreply@anthropic.com.
# Usage: check-attribution.sh <rev-range>     e.g. HEAD (every commit) or base..head
# ALLOWED_AUTHOR overrides the allowed author name.
set -euo pipefail

range=${1:?usage: check-attribution.sh <rev-range>}
allowed=${ALLOWED_AUTHOR:-Kauã Vilas Boas}
markers='^co-authored-by:|^claude-session:|generated with \[?claude code|noreply@anthropic\.com'
status=0

while IFS= read -r sha; do
  author=$(git log -1 --format='%an' "$sha")
  subject=$(git log -1 --format='%s' "$sha")
  if [ "$author" != "$allowed" ]; then
    echo "::error::${sha:0:7} \"$subject\" is authored by '$author', not '$allowed'."
    status=1
  fi
  if git log -1 --format='%B' "$sha" | grep -Eiq "$markers"; then
    echo "::error::${sha:0:7} \"$subject\" carries attribution in its message."
    status=1
  fi
done < <(git rev-list "$range")

exit $status

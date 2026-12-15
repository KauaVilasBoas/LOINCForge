#!/usr/bin/env bash
# Fails when a commit in the range credits anyone but the allowed author or a bot ADR 007 allows: another author, or
# a message with a Co-authored-by or Claude-Session trailer, a "Generated with Claude Code" line or
# noreply@anthropic.com.
# Usage: check-attribution.sh <rev-range>     e.g. HEAD (every commit) or base..head
# ALLOWED_AUTHOR overrides the allowed author name.
set -euo pipefail

range=${1:?usage: check-attribution.sh <rev-range>}
allowed=${ALLOWED_AUTHOR:-Kauã Vilas Boas}
# ADR 007: release-please (through GITHUB_TOKEN) and Dependabot, matched by name and email. This lints the identity a
# commit declares; it does not authenticate it (`git commit --author` can claim a bot).
bots=(
  "github-actions[bot] <41898282+github-actions[bot]@users.noreply.github.com>"
  "dependabot[bot] <49699333+dependabot[bot]@users.noreply.github.com>"
)
markers='^co-authored-by:|^claude-session:|generated with \[?claude code|noreply@anthropic\.com'
status=0

is_allowed_bot() {
  local bot
  for bot in "${bots[@]}"; do
    [ "$1" = "$bot" ] && return 0
  done
  return 1
}

while IFS= read -r sha; do
  author=$(git log -1 --format='%an' "$sha")
  identity=$(git log -1 --format='%an <%ae>' "$sha")
  subject=$(git log -1 --format='%s' "$sha")
  if [ "$author" != "$allowed" ] && ! is_allowed_bot "$identity"; then
    echo "::error::${sha:0:7} \"$subject\" is authored by '$identity', not '$allowed' or a bot ADR 007 allows."
    status=1
  fi
  if git log -1 --format='%B' "$sha" | grep -Eiq "$markers"; then
    echo "::error::${sha:0:7} \"$subject\" carries attribution in its message."
    status=1
  fi
done < <(git rev-list "$range")

exit $status

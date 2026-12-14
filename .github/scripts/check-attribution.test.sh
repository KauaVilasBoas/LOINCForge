#!/usr/bin/env bash
# Self-test for check-attribution.sh: builds a throwaway repository per case and checks the exit code.
# Usage: bash .github/scripts/check-attribution.test.sh
set -euo pipefail

script="$(cd "$(dirname "$0")" && pwd)/check-attribution.sh"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failures=0
case_number=0

# expect <exit code> <description> <author name> <commit message>
expect() {
  local want=$1 description=$2 name=$3 message=$4
  case_number=$((case_number + 1))
  local repo="$work/case-$case_number"
  git init -q -b main "$repo"
  git -C "$repo" -c user.name="$name" -c user.email=author@example.com commit -q --allow-empty -m "$message"
  local got=0
  (cd "$repo" && ALLOWED_AUTHOR="Kauã Vilas Boas" bash "$script" HEAD >/dev/null 2>&1) || got=$?
  if [ "$got" -eq "$want" ]; then
    echo "ok - $description"
  else
    echo "not ok - $description (exit $got, want $want)"
    failures=$((failures + 1))
  fi
}

expect 0 "a clean commit by the allowed author passes" "Kauã Vilas Boas" "feat(core): add tenants"
expect 0 "mentioning attribution in prose is not a trailer" "Kauã Vilas Boas" "docs: explain the attribution check"
expect 1 "a co-author trailer fails" "Kauã Vilas Boas" $'feat: x\n\nCo-authored-by: Claude <noreply@anthropic.com>'
expect 1 "a co-author trailer of a person fails too" "Kauã Vilas Boas" $'feat: x\n\nCo-Authored-By: Someone <someone@example.com>'
expect 1 "a Claude-Session trailer fails" "Kauã Vilas Boas" $'feat: x\n\nClaude-Session: https://claude.ai/code/session_1'
expect 1 "a Claude Code footer fails" "Kauã Vilas Boas" $'feat: x\n\n🤖 Generated with [Claude Code](https://claude.com/claude-code)'
expect 1 "another author fails" "Someone Else" "feat: x"

if [ "$failures" -ne 0 ]; then
  echo "$failures case(s) failed"
  exit 1
fi
echo "all $case_number cases passed"

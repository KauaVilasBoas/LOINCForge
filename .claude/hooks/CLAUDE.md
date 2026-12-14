# .claude/hooks: Claude Code hooks

Deterministic guards wired in `.claude/settings.json`. A rule that must never be skipped lives here, not in a
`CLAUDE.md` (Claude Code in Action: convention in `CLAUDE.md`, task procedure in a skill, unskippable rule in a hook).

| Hook | Event | What it does |
|---|---|---|
| `guard-secrets.mjs` | PreToolUse `Edit\|Write\|MultiEdit` | blocks content that looks like a real credential |
| `guard-shell.mjs` | PreToolUse `Bash\|PowerShell\|Monitor` | blocks `.env` reads, `user-secrets list`, force pushes, pushes to `main`, `--no-verify`, broad recursive deletes, `terraform apply/destroy`, and any co-author trailer, `Claude-Session` or "Generated with Claude Code" in git or GitHub content |
| `format-on-edit.mjs` | PostToolUse `Edit\|Write\|MultiEdit` | formats the edited file once CSharpier, Ruff or Prettier is installed in the worktree that holds it; only files of this repository (same `git rev-parse --git-common-dir` as `CLAUDE_PROJECT_DIR`, any worktree), so another repository's formatter never runs; never fails |
| `instructions-log.mjs` | InstructionsLoaded | appends each loaded `CLAUDE.md` to `<CLAUDE_CONFIG_DIR>/logs/instructions-loaded.jsonl`, the orchestrator's proof that a session loaded its worktree's rules |

## Rules

- Contract (`lib/hook-io.mjs`): exit 0 allows, exit 2 blocks with the reason on stderr. Never any other code: exit 1
  is a non-blocking error and the action would run.
- A guard fails open on an unusable event (nothing to inspect) and fails closed on a match.
- Every change to a hook comes with a test in `hooks.test.mjs`, written first. Fake credentials are assembled at
  runtime so the test file never holds a literal secret.
- A block message tells Claude what to do instead (open a pull request, remove the trailer, ask the user).
- An edit made through the shell (`sed`, `cat >`) does not trigger the `Edit|Write` hooks. Edit files with the edit
  tools.
- A new formatter goes into `format-on-edit.mjs` with its "is it installed?" check, so the hook stays a no-op until
  the front that needs it scaffolds its tools.

## Commands

- Self-test: `node --test ".claude/hooks/*.test.mjs"` (also the `hooks` job in CI).

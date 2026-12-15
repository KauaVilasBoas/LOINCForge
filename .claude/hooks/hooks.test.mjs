// Self-test for the Claude Code hooks: `node --test ".claude/hooks/*.test.mjs"`
// Black-box: spawns each hook with a stdin payload and checks the exit code (0 = allow, 2 = block).
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, writeFileSync } from "node:fs";
import os from "node:os";
import path from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";

const dir = path.dirname(fileURLToPath(import.meta.url));
const scratch = mkdtempSync(path.join(os.tmpdir(), "loincforge-hooks-"));
// Every run logs to a throwaway config dir, so instructions-log never touches the real ~/.claude.
const configDir = mkdtempSync(path.join(scratch, "config-"));
const spawnHook = (hook, stdin, options = {}) =>
  spawnSync(process.execPath, [path.join(dir, hook)], {
    input: stdin,
    encoding: "utf8",
    env: { ...process.env, CLAUDE_CONFIG_DIR: configDir },
    ...options,
  });
const run = (hook, stdin, options) => spawnHook(hook, stdin, options).status;
const toolInput = (tool_input) => JSON.stringify({ tool_input });
const shell = (command, options) => run("guard-shell.mjs", toolInput({ command }), options);

const scratchFile = (name, content) => {
  const file = path.join(scratch, name);
  writeFileSync(file, content);
  return file;
};

// A git repository whose HEAD names `branch` (unborn: symbolic-ref works without commits).
const repoOn = (branch) => {
  const repo = mkdtempSync(path.join(scratch, "repo-"));
  spawnSync("git", ["init", "-q", "-b", branch], { cwd: repo });
  return repo;
};

// Fake credentials are assembled at runtime so this file never contains a literal secret
// (guard-secrets would refuse to write it).
const fake = {
  aws: "AKIA" + "Z".repeat(16),
  github: "ghp" + "_" + "a".repeat(36),
  openrouter: "sk-or-v1-" + "ab".repeat(32),
  anthropic: "sk-ant-" + "api03-" + "x".repeat(40),
  pem: "-----BEGIN " + "PRIVATE KEY-----",
};

test("guard-secrets blocks credentials in Write, Edit and MultiEdit payloads", () => {
  assert.equal(run("guard-secrets.mjs", toolInput({ content: `AWS_KEY=${fake.aws}` })), 2);
  assert.equal(run("guard-secrets.mjs", toolInput({ new_string: fake.github })), 2);
  assert.equal(run("guard-secrets.mjs", toolInput({ edits: [{ new_string: fake.openrouter }] })), 2);
  assert.equal(run("guard-secrets.mjs", toolInput({ content: fake.anthropic })), 2);
  assert.equal(run("guard-secrets.mjs", toolInput({ content: fake.pem })), 2);
});

test("guard-secrets allows placeholders and ordinary code", () => {
  for (const content of [
    "OPENROUTER_API_KEY=sk-or-v1-your-key-here",
    "ANTHROPIC_API_KEY=",
    'builder.Configuration["Llm:ApiKey"]',
    "const skLearnVersion = '1.5';",
  ]) {
    assert.equal(run("guard-secrets.mjs", toolInput({ content })), 0, content);
  }
});

test("guard-shell blocks secret reads, force pushes, broad deletes and terraform apply/destroy", () => {
  for (const command of [
    "cat .env",
    "Get-Content src/ai/.env.local",
    "type .env.production",
    "dotnet user-secrets list --project src/core/LoincForge.Api",
    "git push --force origin main",
    "git push -f",
    "git push --force-with-lease origin feat/1-tenants",
    "cd src && rm -rf /",
    "rm -rf ~",
    "rm -fr ..",
    'Remove-Item -Recurse -Force "C:\\"',
    "Remove-Item -rec -Force .",
    "Remove-Item -R *",
    "rm --recursive ~",
    "rm -Rf /",
    "rmdir /s C:\\",
    "terraform -chdir=deploy/terraform destroy",
    "terraform apply -auto-approve",
  ]) {
    assert.equal(shell(command), 2, command);
  }
});

test("guard-shell allows routine commands", () => {
  for (const command of [
    "cat .env.example",
    "dotnet test",
    "git push origin feat/1-tenants",
    "git push -u origin feat/1-tenants",
    "rm -rf src/core/LoincForge.Api/bin",
    "Remove-Item -Recurse -Force src/web/node_modules",
    "Remove-Item -Force .",
    "Remove-Item -Force -Confirm:$false *",
    'node -e "console.log(process.env.CLAUDE_PROJECT_DIR)"',
    "terraform plan",
    "uv run pytest",
  ]) {
    assert.equal(shell(command), 0, command);
  }
});

test("guard-shell blocks AI attribution in git and gh content", () => {
  const trailerFile = scratchFile("commit-msg.txt", "feat: x\n\nCo-authored-by: Claude <noreply@anthropic.com>\n");
  const bodyFile = scratchFile("issue-body.md", "## Scope\n\nGenerated with Claude Code\n");
  for (const command of [
    'git commit -m "feat: x" -m "Co-authored-by: Claude <noreply@anthropic.com>"',
    "git commit -F - <<'EOF'\nfeat: x\n\nCo-Authored-By: Someone Else <someone@example.com>\nEOF",
    'git commit -m "feat: x" -m "Claude-Session: https://claude.ai/code/session_1"',
    'gh pr create --title "feat: x" --body "🤖 Generated with [Claude Code](https://claude.com/claude-code)"',
    `gh issue create --title "feat: x" --body-file "${bodyFile}"`,
    `git commit -F "${trailerFile}"`,
    `git commit --file=${trailerFile}`,
    'gh issue comment 3 --body "Thanks!\n\nnoreply@anthropic.com"',
  ]) {
    assert.equal(shell(command), 2, command);
  }
});

test("guard-shell allows clean git and gh content", () => {
  const cleanFile = scratchFile("clean-body.md", "## Scope\n\n- Tenants with RLS\n");
  for (const command of [
    'git commit -m "feat(core): add tenants"',
    `gh issue create --title "feat: x" --body-file "${cleanFile}"`,
    'git log --grep "Co-authored-by"',
    'gh issue list --search "Generated with Claude Code"',
    `git commit -F "${path.join(scratch, "missing.txt")}"`,
  ]) {
    assert.equal(shell(command), 0, command);
  }
});

test("guard-shell blocks pushes to main and skipped git hooks", () => {
  for (const command of [
    "git push origin main",
    "git push -u origin main",
    "git push origin HEAD:main",
    "git push origin +main",
    "git push origin feat/1-x:main",
    "git push origin --delete main",
    "git push --all origin",
    'git commit --no-verify -m "x"',
    'git commit -n -m "x"',
  ]) {
    assert.equal(shell(command), 2, command);
  }
});

test("guard-shell decides a bare git push by the current branch", () => {
  const onMain = repoOn("main");
  const onFeature = repoOn("feat/1-x");
  for (const command of ["git push", "git push origin", "git push -u origin"]) {
    assert.equal(shell(command, { cwd: onMain }), 2, `${command} on main`);
    assert.equal(shell(command, { cwd: onFeature }), 0, `${command} on feat/1-x`);
  }
  assert.equal(shell("git push origin feat/1-x", { cwd: onMain }), 0, "explicit feature refspec from main");
});

test("guard-shell resolves a HEAD refspec to the current branch", () => {
  const onMain = repoOn("main");
  const onFeature = repoOn("feat/1-x");
  for (const command of ["git push origin HEAD", "git push -u origin HEAD", "git push origin @"]) {
    assert.equal(shell(command, { cwd: onMain }), 2, `${command} on main`);
    assert.equal(shell(command, { cwd: onFeature }), 0, `${command} on feat/1-x`);
  }
});

test("instructions-log appends one JSON line per event and never blocks", () => {
  const logDir = mkdtempSync(path.join(scratch, "log-"));
  const env = { ...process.env, CLAUDE_CONFIG_DIR: logDir };
  const payload = JSON.stringify({
    session_id: "s1",
    file_path: "C:/repo/src/core/CLAUDE.md",
    load_reason: "nested_traversal",
    transcript_path: "C:/tmp/t.jsonl",
  });
  assert.equal(run("instructions-log.mjs", payload, { env }), 0);
  const lines = readFileSync(path.join(logDir, "logs", "instructions-loaded.jsonl"), "utf8").trim().split("\n");
  assert.equal(lines.length, 1);
  const entry = JSON.parse(lines[0]);
  assert.equal(entry.load_reason, "nested_traversal");
  assert.equal(entry.file_path, "C:/repo/src/core/CLAUDE.md");
  assert.equal(entry.transcript_path, undefined);
  assert.ok(entry.t);
});

test("every hook fails open on an unusable event", () => {
  for (const hook of ["guard-secrets.mjs", "guard-shell.mjs", "format-on-edit.mjs", "instructions-log.mjs"]) {
    for (const stdin of ["", "null", "not json", "42", "{}", '{"tool_input":null}']) {
      assert.equal(run(hook, stdin), 0, `${hook} <- ${stdin}`);
    }
  }
});

test("format-on-edit is a silent no-op when no formatter is installed", () => {
  assert.equal(run("format-on-edit.mjs", toolInput({ file_path: "src/core/LoincForge.Domain/Tenant.cs" })), 0);
  assert.equal(run("format-on-edit.mjs", toolInput({ file_path: "README.md" })), 0);
});

// A fake Prettier that overwrites the file it is given, so a test sees whether the hook ran it.
const withFakePrettier = (root) => {
  const bin = path.join(root, "src", "web", "node_modules", "prettier", "bin");
  mkdirSync(bin, { recursive: true });
  writeFileSync(path.join(bin, "prettier.cjs"), 'require("fs").writeFileSync(process.argv.at(-1), "formatted\\n");\n');
  return root;
};
const formatIn = (file, projectDir) =>
  run("format-on-edit.mjs", toolInput({ file_path: file }), {
    env: { ...process.env, CLAUDE_CONFIG_DIR: configDir, CLAUDE_PROJECT_DIR: projectDir },
  });

const unformattedFile = (dir) => {
  const file = path.join(dir, "app.ts");
  writeFileSync(file, "const x=1\n");
  return file;
};

test("format-on-edit uses the formatter of the project worktree that holds the file, not the main checkout", () => {
  const mainCheckout = repoOn("main");
  spawnSync("git", ["-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-q", "--allow-empty", "-m", "x"], {
    cwd: mainCheckout,
  });
  const worktree = path.join(scratch, `worktree-${path.basename(mainCheckout)}`);
  spawnSync("git", ["worktree", "add", "-q", "-b", "feat/1-x", worktree], { cwd: mainCheckout });
  const file = unformattedFile(withFakePrettier(worktree));
  assert.equal(formatIn(file, mainCheckout), 0);
  assert.equal(readFileSync(file, "utf8"), "formatted\n");
});

test("format-on-edit never runs a formatter from outside the project's repository", () => {
  const project = withFakePrettier(repoOn("main"));
  const foreignRepo = unformattedFile(withFakePrettier(repoOn("main")));
  const looseFile = unformattedFile(mkdtempSync(path.join(scratch, "loose-")));
  for (const file of [foreignRepo, looseFile]) {
    assert.equal(formatIn(file, project), 0);
    assert.equal(readFileSync(file, "utf8"), "const x=1\n", file);
  }
});

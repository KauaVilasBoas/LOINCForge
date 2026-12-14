#!/usr/bin/env node
// PreToolUse guard for Bash|PowerShell|Monitor: blocks commands that leak secrets, cause hard-to-undo damage,
// push straight to main, skip git hooks, or put AI attribution into git or GitHub content.
// Claude should ask the user to run these manually when they are really needed.
// ponytail: regex/token heuristics, not a shell parser - obfuscated commands can slip through; the permission
// deny list, the CI attribution check and GitHub push protection are the other layers.
import { execFileSync } from "node:child_process";
import { readFileSync, statSync } from "node:fs";
import path from "node:path";
import { block, parseHookEvent, readStdinRaw } from "./lib/hook-io.mjs";

const RULES = [
  // `.env`, `.env.local`, `src/ai/.env.production`... but not `.env.example` or `process.env.X`.
  ["reads or touches a secret .env file", /(?:^|[\s"'`=/\\])\.env(?!\.example\b)(?:\.[\w.-]+)?(?=$|[\s"'`;|&)])/],
  ["prints dotnet user-secrets", /\buser-secrets\s+list\b/i],
  ["force-pushes", /\bgit\s+push\b[^;&|\n]*\s(?:--force(?:-with-lease)?|-f)(?=\s|$)/],
  ["applies or destroys cloud infrastructure", /\bterraform\b[^;&|\n]*\s(?:apply|destroy)\b/],
];

const DELETE_COMMANDS = new Set(["rm", "remove-item", "ri", "del", "rd", "rmdir"]);
const BROAD_TARGET = /^(?:\/\*?|~[\\/]?|\$home[\\/]?|\$env:userprofile[\\/]?|\.{1,2}[\\/]?|\*|[a-z]:[\\/]?)$/i;
// An rm-style short-flag cluster holding r/R (-r, -rf, -fR), --recursive, any PowerShell prefix of -Recurse, or /s.
// Words like -Force are not flag clusters, so they do not count.
const RECURSIVE_FLAG = /^(?:-[dfirv]*r[dfirv]*|--recursive|-r(?:e(?:c(?:u(?:r(?:se?)?)?)?)?)?|\/s)$/i;

// Text that would credit someone other than Kauã: any co-author trailer, Claude Code's session trailer and footer.
const ATTRIBUTION = [/co-authored-by:/i, /claude-session:/i, /generated with \[?claude code/i, /noreply@anthropic\.com/i];
// Commands that write commit messages, tags, notes or GitHub text.
const WRITES_CONTENT = /\bgit\s+(?:commit|tag|notes|merge)\b|\bgh\s+(?:(?:pr|issue|release)\s+(?:create|edit|comment|review|merge)|api)\b/;
const FILE_FLAGS = new Set(["--body-file", "-F", "--file"]);
const MAX_MESSAGE_FILE_BYTES = 1024 * 1024;
const PROTECTED_BRANCHES = new Set(["main", "master"]);

const tokenize = (text) => [...text.matchAll(/"([^"]*)"|'([^']*)'|(\S+)/g)].map((m) => m[1] ?? m[2] ?? m[3]);
const segments = (command) => command.split(/&&|\|\||[;|\n]/).map(tokenize);

// True when a recursive delete targets root, home, the drive, the current/parent dir or a bare wildcard.
function isBroadRecursiveDelete(command) {
  return segments(command).some((tokens) => {
    if (!DELETE_COMMANDS.has(tokens[0]?.toLowerCase())) return false;
    const recursive = tokens.some((t) => RECURSIVE_FLAG.test(t));
    return recursive && tokens.slice(1).some((t) => !t.startsWith("-") && BROAD_TARGET.test(t));
  });
}

// Files a git or gh command reads its message or body from: `-F f`, `--file f`, `--file=f`, `--body-file f`.
function messageFiles(command) {
  const tokens = tokenize(command);
  const files = [];
  tokens.forEach((token, i) => {
    const inline = token.match(/^--(?:body-)?file=(.+)$/);
    if (inline) files.push(inline[1]);
    else if (FILE_FLAGS.has(token) && tokens[i + 1]) files.push(tokens[i + 1]);
  });
  return files.filter((file) => file !== "-");
}

function readSmallFile(file) {
  try {
    const resolved = path.resolve(file);
    return statSync(resolved).size <= MAX_MESSAGE_FILE_BYTES ? readFileSync(resolved, "utf8") : "";
  } catch {
    return ""; // A missing file holds nothing to check; the command itself will fail.
  }
}

function carriesAttribution(command) {
  if (!WRITES_CONTENT.test(command)) return false;
  const texts = [command, ...messageFiles(command).map(readSmallFile)];
  return texts.some((text) => ATTRIBUTION.some((marker) => marker.test(text)));
}

function currentBranch() {
  try {
    return execFileSync("git", ["symbolic-ref", "--short", "-q", "HEAD"], { encoding: "utf8", stdio: "pipe" }).trim();
  } catch {
    return ""; // Detached HEAD or not a repository: nothing to protect.
  }
}

// The destination branch of a refspec: `main`, `+main`, `HEAD:main`, `feat/x:main`, `:main`, `refs/heads/main`.
// A bare `HEAD` or `@` means the branch that is checked out.
function destination(refspec) {
  const branch = refspec.replace(/^\+/, "").split(":").pop().replace(/^refs\/heads\//, "");
  return branch === "HEAD" || branch === "@" ? currentBranch() : branch;
}

function pushesMain(command) {
  return segments(command).some((tokens) => {
    const push = tokens.indexOf("push");
    if (push < 1 || !tokens.slice(0, push).includes("git")) return false;
    const args = tokens.slice(push + 1);
    if (args.includes("--all") || args.includes("--mirror")) return true;
    const [, ...refspecs] = args.filter((arg) => !arg.startsWith("-"));
    if (refspecs.length > 0) return refspecs.some((refspec) => PROTECTED_BRANCHES.has(destination(refspec)));
    return PROTECTED_BRANCHES.has(currentBranch());
  });
}

function skipsGitHooks(command) {
  return segments(command).some((tokens) => {
    if (!tokens.includes("git")) return false;
    return tokens.includes("--no-verify") || (tokens.includes("commit") && tokens.includes("-n"));
  });
}

const event = parseHookEvent(readStdinRaw());
if (event === null) process.exit(0);

const command = event.tool_input?.command;
if (typeof command !== "string") process.exit(0);

const hit = RULES.find(([, re]) => re.test(command));
if (hit) block(`Blocked by guard-shell: this command ${hit[0]}. Ask the user to run it themselves if it is really needed.`);
if (isBroadRecursiveDelete(command)) {
  block("Blocked by guard-shell: this command recursively deletes a broad target. Ask the user to run it themselves.");
}
if (carriesAttribution(command)) {
  block(
    "Blocked by guard-shell: this git/gh command carries attribution (a Co-authored-by trailer, Claude-Session, " +
      "'Generated with Claude Code' or noreply@anthropic.com). LOINCForge commits, pull requests and issues are " +
      "authored by Kauã only: remove that text and run it again.",
  );
}
if (pushesMain(command)) {
  block("Blocked by guard-shell: this command pushes to main. Push a feature branch and open a pull request instead.");
}
if (skipsGitHooks(command)) {
  block("Blocked by guard-shell: this command skips git hooks. Fix what the hook reports instead of bypassing it.");
}
process.exit(0);

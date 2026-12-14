#!/usr/bin/env node
// InstructionsLoaded hook: appends one JSON line per CLAUDE.md or rule that enters a session's context.
// Orchestrated waves use the log as proof that a work session loaded its worktree's rules.
// Log: <CLAUDE_CONFIG_DIR or ~/.claude>/logs/instructions-loaded.jsonl (each Claude account keeps its own).
// Evidence only - always exits 0, so a logging failure never blocks a session.
import { appendFileSync, mkdirSync } from "node:fs";
import os from "node:os";
import path from "node:path";
import { parseHookEvent, readStdinRaw } from "./lib/hook-io.mjs";

try {
  const event = parseHookEvent(readStdinRaw());
  if (event !== null) {
    const { transcript_path, prompt_id, effort, hook_event_name, ...fields } = event;
    const dir = path.join(process.env.CLAUDE_CONFIG_DIR || path.join(os.homedir(), ".claude"), "logs");
    mkdirSync(dir, { recursive: true });
    const line = { t: new Date().toLocaleString("sv-SE"), ...fields };
    appendFileSync(path.join(dir, "instructions-loaded.jsonl"), `${JSON.stringify(line)}\n`);
  }
} catch {
  // Evidence only.
}
process.exit(0);

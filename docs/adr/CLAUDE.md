# docs/adr: architecture decision records

One file per significant decision: `NNN-kebab-case-title.md`, numbered in order, never renumbered or reused.

## When to write one

- An invariant in the root `CLAUDE.md` changes (that needs a new ADR, not an edit of the old one).
- A technology, pattern or boundary is chosen and switching later would be expensive.
- An earlier decision is reversed: the new ADR says "Supersedes NNN" and the old one gets
  "Status: Superseded by NNN". Its text is otherwise left alone.

## Template

```markdown
# NNN. Title as a decision ("Core in .NET, AI in Python")

- Status: Proposed | Accepted | Superseded by NNN
- Date: YYYY-MM-DD
- Issue: #n (when one drove it)
- Corrected: YYYY-MM-DD, #n. What was wrong. The decision is unchanged. (optional, one line per correction)

## Context
What forces the decision: the problem, constraints, facts with sources.

## Decision
What we do, stated so a reviewer can check code against it.

## Consequences
What gets easier, what gets harder, what we now must keep doing.

## Alternatives considered
Each option with the reason it lost.
```

## Rules

- A factual error is fixed in the ADR's own text, with a header line
  `- Corrected: YYYY-MM-DD, #n. <what was wrong>. The decision is unchanged.` A decision that changes needs a new ADR.
- Short: a reader gets the decision in two minutes. Detail lives in code, `CLAUDE.md` files or research docs.
- When an ADR is added or superseded, update the decisions table in `README.md` in the same PR.

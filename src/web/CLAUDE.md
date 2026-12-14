# src/web: React review app

The mapper's screens: catalogs, review queue (approve, change candidate, reject, no LOINC applies), LOINC search
with the six axes, coverage dashboard. Area label: `area: web`.

Status: empty. The Phase 2 issue "feat(web): React skeleton and review queue" scaffolds it; update this file in that
PR.

## Rules

- React + TypeScript (Vite SPA), strict TypeScript. It talks only to the core API, never to the AI service.
- Keyboard-first review: a mapper clears a queue without the mouse.
- Show why: every candidate shows its confidence and the LOINC axes that match or differ from the local test.
- Accessibility basics: labels, focus order, contrast; errors announced, not only colored.
- No tenant data in logs or analytics.

## Commands

None yet: the skeleton issue adds `npm ci`, lint, format check, typecheck, test and build here.

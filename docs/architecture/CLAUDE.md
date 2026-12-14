# docs/architecture: the system map

`diagram.py` draws every component of LOINCForge with its technology's icon, grouped by layer, plus the main flows.
It renders `architecture.png`, which the README embeds. The diagram is part of the code: it is always current.

## When to update it (same PR as the change)

- A component, service, worker or job is added, removed, renamed or changes language or framework.
- An integration, data store, queue, identity provider or standard is added or replaced.
- A phase-4 part gets built: drop its "(phase 4)" label and its dashed edge.
- The cloud target is decided: replace the "to be decided" node with the provider's icons.

## How

1. Edit `diagram.py`: one node per component, inside the cluster of its layer; edges only for the main flows (the
   Platform cluster is a legend and carries no edges).
2. Render from the repo root: `uv run docs/architecture/diagram.py` (needs Graphviz: `winget install
   Graphviz.Graphviz`; the script finds it in Program Files when it is not on PATH).
3. Open `architecture.png` and check that labels do not overlap and every new node is there.
4. Commit `diagram.py` and `architecture.png` together.

## Icon rules

- Use the `diagrams` library's official icons first (`diagrams.programming`, `diagrams.onprem`, `diagrams.azure`,
  `diagrams.aws`...). When a project has none, add its official icon to `icons/` and use `Custom`.
- `icons/keycloak.png` and `icons/opentelemetry.png` come from the CNCF artwork repository
  (github.com/cncf/artwork); their use follows the Linux Foundation trademark policy
  (linuxfoundation.org/trademark-usage).
- Never use the LOINC logo (Regenstrief reserves it) or the HL7 FHIR flame: LOINC and FHIR get generic icons and
  their names with ®.
- Dashed edges and "(phase N)" labels mark what is planned but not built.

# src/shared/contracts: contracts between the core and the AI service

Internal HTTP (`/suggest` and its headers) and queue messages (`MappingRequested`, `MappingSuggested`,
`LoincReleaseLoaded`...). Area label: `area: contracts`.

Status: empty. The first issue that adds a message or an endpoint creates its contract here.

## Rules

- A contract is a Markdown file plus a JSON Schema per message, with one valid example fixture.
- Both sides implement a contract in the same PR, each with a test that holds its types to the schema and fixture.
- Messages share an envelope: `messageId`, `type` with its version (`mapping.requested.v1`), `tenantId`,
  `occurredAt`, `traceparent`, `payload`. camelCase on the wire.
- Changing a required field means a new message version, never an in-place change.
- The publisher sets the tenant from its own context; a consumer takes the tenant from the envelope only.

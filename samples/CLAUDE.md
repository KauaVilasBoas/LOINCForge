# samples: synthetic inputs

Synthetic lab catalogs (CSV, XLSX) and instrument messages (HL7 v2.5.1, ASTM E1394) for demos, adapter tests and
fixtures. Area label: `area: integration`.

Status: empty. The research issue on instrument interfaces defines the message examples; catalog issues add
catalogs.

## Rules

- Synthetic only: no real patient, lab or person data. Patient fields hold obviously fake values.
- Each file has a sibling `.md` or a header comment saying what it shows and which issue added it.
- Messages follow the standard's real structure, so adapters are tested against something realistic; vendor
  dialects are labelled as fictional.
- Keep files small: one sample proves one behavior.

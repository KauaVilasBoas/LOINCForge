# astm-e1394-chemistry-result.astm

Added by #3. One synthetic upload from an analyzer to a LIS in the record layer of CLSI LIS02-A2 (formerly ASTM
E1394): three chemistry results for one specimen. The vendor "ACME Diagnostics", the analyzer "FC1000" and every
identifier are fictional. Values are invented, and nothing comes from a real patient.

What it proves: a reader finds the vendor test code in the fourth component of R.3, keeps the unit string as sent,
and ties each R record to the specimen in the O record above it. Research: `docs/research/instrument-interfaces.md`.

## On the wire versus in this file

- Records end with CR (0x0D) on the wire. This file uses LF so that git and editors keep it readable; readers accept
  CR, LF and CRLF.
- The low-level framing of CLSI LIS01-A2 (ENQ, STX, frame number, ETB/ETX, checksum, EOT) is not shown: physical
  connectivity and framing are out of scope.

## Records

Hierarchy: H (message) > P (patient) > O (order, one specimen) > R (result) > C (comment on the record above). L closes
the message. Field n is written R.n; components are separated by `^`, repeats by `\`.

| Field | Value | Meaning |
|---|---|---|
| H.2 | `\^&` | Delimiter definition: repeat `\`, component `^`, escape `&` (the field delimiter is the character after H) |
| H.5 | `FC1000^ACME-FICTIONAL^1.0^SN-000001` | Sender: model, manufacturer, software version, serial number (component layout varies by vendor) |
| H.10 | `LIS-DEMO` | Receiver |
| H.12 | `P` | Processing ID: production |
| H.13 | `LIS2-A2` | Version of the record standard |
| H.14 | `20261214093000` | Message date and time |
| P.3 | `SYN-PAT-0001` | Practice-assigned patient ID (synthetic) |
| P.6 | `SYNTHETIC^TEST` | Patient name, last^first (obviously fake) |
| P.8 | `19000101` | Birthdate (placeholder) |
| P.9 | `U` | Sex: unknown |
| O.3 | `SYN-SPC-0001` | Specimen ID (the tube barcode) |
| O.5 | `^^^GLU\^^^CREA\^^^K` | Universal test IDs ordered, repeated with `\`; the vendor code is the fourth component |
| O.6 | `R` | Priority: routine |
| O.7 | `20261214080000` | Requested date and time |
| O.16 | `SERUM` | Specimen descriptor, free text in this dialect |
| O.26 | `F` | Report type: final results |
| R.2 | `1`, `2`, `3` | Sequence within the order |
| R.3 | `^^^GLU` | Universal test ID: the vendor test code `GLU` in the fourth component; no LOINC |
| R.4 | `92` | Measurement value, as text |
| R.5 | `mg/dL` | Units as the analyzer sends them (here they happen to be valid UCUM) |
| R.6 | `70 to 99` | Reference range, as text |
| R.7 | `N` / `H` | Abnormal flag: normal, high (R 3 is a high potassium) |
| R.9 | `F` | Result status: final |
| R.11 | `OPER01` | Operator ID |
| R.13 | `20261214092800` | Date and time the test completed |
| R.14 | `FC1000^SN-000001` | Instrument identification |
| C.3, C.4, C.5 | `I`, text, `G` | Comment source (instrument), text, comment type (generic) |
| L.3 | `N` | Termination code: normal end |

## Dialect knobs this sample fixes (configuration, not code)

Delimiters come from H.2; the test code sits in R.3 component 4; R.14 holds model and serial; units and reference
ranges are free text. Other vendors move each of these (see the research file, section "Vendor dialects").

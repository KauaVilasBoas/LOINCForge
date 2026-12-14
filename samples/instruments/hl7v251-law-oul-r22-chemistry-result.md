# hl7v251-law-oul-r22-chemistry-result.hl7

Added by #3. One synthetic IHE LAW "AWOS Status Change" [LAB-29]: an analyzer sends three chemistry results to its
Analyzer Manager (a LIS or middleware) as an HL7 v2.5.1 `OUL^R22`, basic interface only (no patient group, no
options). The vendor "ACME Diagnostics", the analyzer "FC1000" and every identifier are fictional. Values are
invented.

What it proves: a reader takes the vendor test code from OBX-3 with its coding system, the UCUM unit from OBX-6, the
device from OBX-18, the run from OBX-4 and the specimen container from SAC-3. Research:
`docs/research/instrument-interfaces.md`.

## On the wire versus in this file

- Segments end with CR (0x0D). This file uses LF; readers accept CR, LF and CRLF.
- On the network the message is wrapped in MLLP (0x0B before, 0x1C 0x0D after). That framing is not shown.

## Segments

Order follows the LAB-29 static definition: MSH, SPECIMEN (SPM, CONTAINER (SAC), ORDER (OBR, ORC, RESULT (OBX...))).

| Field | Value | Meaning |
|---|---|---|
| MSH-2 | `^~\&` | Encoding characters: component, repeat, escape, subcomponent |
| MSH-3 | `ACME-FC1000` | Sending application: the analyzer |
| MSH-5 | `LIS-DEMO` | Receiving application: the Analyzer Manager |
| MSH-9 | `OUL^R22^OUL_R22` | Message type, trigger, structure |
| MSH-10 | `SYN-MSG-0001` | Message control ID, echoed in the ACK^R22 |
| MSH-12 | `2.5.1` | HL7 version |
| MSH-15, MSH-16 | `NE`, `AL` | LAW never asks for accept ACKs and always asks for application ACKs |
| MSH-18 | `UNICODE UTF-8` | Character set; every LAW actor supports UTF-8 |
| MSH-21 | `LAB-29^IHE` | Message profile: LAW transaction LAB-29 |
| SPM-4 | `SER^Serum^HL70487` | Specimen type from HL7 table 0487 |
| SPM-11 | `P` | Specimen role: patient (`Q` would be a QC specimen) |
| SAC-3 | `SYN-CNT-0001` | Container ID: in LAW the tube identifies the specimen; SPM-2 needs the specimen option |
| OBR-2 | `AWOS-SYN-0001` | AWOS ID the Analyzer Manager assigned to this work order step |
| OBR-4 | `CHEM3^Chemistry panel of 3 tests^99ACME` | Ordered test, vendor-defined code |
| ORC-1 | `SC` | Order control: status changed |
| ORC-5 | `CM` | Order status: completed, so the RESULT group follows |
| OBX-2 | `NM` | Value type: numeric |
| OBX-3 | `GLU^Glucose^99ACME` | Observation ID: vendor code, text, vendor coding system (`99zzzz`); no LOINC alternate |
| OBX-4 | `1` | Run number (several runs of one test would be 1, 2, ...) |
| OBX-5 | `92` | Value |
| OBX-6 | `mg/dL^mg/dL^UCUM` | Unit: UCUM code, human-readable text, coding system |
| OBX-7 | `70-99` | Reference range |
| OBX-8 | `N` / `H` | Interpretation: normal, high |
| OBX-11 | `F` | Result status: final, a candidate to report |
| OBX-16 | `OPER01` | Responsible observer (ID only) |
| OBX-18 | `FC1000^^ACME-FICTIONAL~SN-000001^^ACME-FICTIONAL` | Equipment: first repeat model and manufacturer, second repeat serial number |
| OBX-19 | `20261214092800` | Date and time of the analysis |
| OBX-29 | `RSLT` | Observation type: result (pre-adopted from v2.8.1) |

## Not shown

Patient demographics (option LAW_PAT_DEM), QC material (INV), reruns and reflex, dilutions, and the ACK^R22 reply.

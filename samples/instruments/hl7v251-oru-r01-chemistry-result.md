# hl7v251-oru-r01-chemistry-result.hl7

Added by #3. One synthetic HL7 v2.5.1 `ORU^R01` from a LIS to an EHR: the same three chemistry results after the LIS
has verified them, coded with the lab's own local codes and pt-BR names, and no LOINC. This is the message
LOINCForge exists for: the approved mapping would add LOINC as an alternate identifier in OBX-3. The lab, hospital,
codes and patient are fictional, and the values are invented.

It is a generic v2.5.1 result message, not a conformance example of a specific implementation guide: a public health
guide (ELR) would also require SFT, ordering provider, performing organization and other fields.

What it proves: a reader takes the local test code and name from OBX-3, the unit from OBX-6 and the specimen from
the SPM at the end of the order group. Research: `docs/research/instrument-interfaces.md`.

## On the wire versus in this file

Segments end with CR (0x0D). This file uses LF; readers accept CR, LF and CRLF. MLLP framing is not shown.

## Segments

| Field | Value | Meaning |
|---|---|---|
| MSH-3, MSH-4 | `LIS-DEMO`, `DEMO-LAB` | Sending application and facility: the LIS |
| MSH-5, MSH-6 | `EHR-DEMO`, `DEMO-HOSPITAL` | Receiving application and facility |
| MSH-9 | `ORU^R01^ORU_R01` | Unsolicited observation result |
| MSH-12 | `2.5.1` | HL7 version |
| MSH-18 | `UNICODE UTF-8` | Character set |
| PID-3 | `SYN-PAT-0001^^^DEMO-LAB^MR` | Patient ID, assigning authority, type MR (synthetic) |
| PID-5 | `SYNTHETIC^TEST^^^^^S` | Name; name type `S` marks a pseudonym |
| PID-7, PID-8 | `19000101`, `U` | Birthdate placeholder, sex unknown |
| ORC-1 | `RE` | Order control: observations to follow |
| ORC-2, ORC-3 | `PLC-0001^EHR-DEMO`, `FIL-0001^DEMO-LAB` | Placer and filler order numbers |
| OBR-4 | `L-BQ3^PAINEL BIOQUIMICO 3^99DLB` | Ordered panel, local code system `99DLB` |
| OBR-7 | `20261214080000` | Observation (collection) date and time |
| OBR-22 | `20261214093500` | Results reported or status changed |
| OBR-25 | `F` | Order result status: final |
| OBX-3 | `L-GLI^GLICOSE JEJUM^99DLB` | Local code, local pt-BR name, local coding system; the LOINC triplet (OBX-3.4 to 3.6) is empty |
| OBX-5 | `92` | Value |
| OBX-6 | `mg/dL^mg/dL^UCUM` | UCUM unit |
| OBX-7 | `70-99` | Reference range |
| OBX-8 | `N` / `H` | Abnormal flag |
| OBX-11 | `F` | Result status: final |
| OBX-14 | `20261214080000` | Observation date and time (specimen collection) |
| OBX-19 | `20261214092800` | Analysis date and time |
| SPM-2 | `^SYN-SPC-0001&DEMO-LAB` | Specimen ID assigned by the filler |
| SPM-4 | `SER^Serum^HL70487` | Specimen type |
| SPM-11 | `P` | Specimen role: patient |
| SPM-17 | `20261214080000` | Collection date and time |

## Why no LOINC code here

LOINC content stays out of git (ADR 006, which superseded ADR 004 after the licensing research in #1). The sample
also shows the common case the product targets: a result that leaves the LIS with only a local code.

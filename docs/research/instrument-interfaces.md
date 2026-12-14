# How lab instruments and the LIS exchange orders and results

Issue: [#3](https://github.com/KauaVilasBoas/LOINCForge/issues/3) · Researched: 2026-12-14 · Feeds: #30, #31, #32, #15

This file summarizes the standards in our own words. CLSI and ASTM documents are paid: what follows comes from their
public catalog pages, from IHE and HL7 documents that are free to read, and from vendor interface manuals published
by the manufacturers. Nothing from a paid standard is quoted. Claims we could not check are listed under
[Not verified](#not-verified).

## Summary

- An analyzer reports a result with its own vendor test code, not LOINC. Two families of protocols carry it: the
  legacy CLSI LIS01/LIS02 pair (formerly ASTM E1381/E1394), and the IHE Laboratory Analytical Workflow (LAW) profile
  on HL7 v2.5.1. Between the analyzer and the LIS there is often middleware that applies rules before results reach
  the LIS.
- LAW recommends LOINC in OBX-3 but allows vendor-defined codes, and UCUM units with exceptions. ASTM carries a vendor
  code and a free-text unit.
- LIVD files, published by manufacturers, map vendor codes to suggested LOINC codes. One vendor code can need
  different LOINC codes depending on specimen and result type, and in a study of five US medical centers, 136 of the
  331 tests covered by LIVD files carried a LOINC code different from the LIVD suggestion.
- For LOINCForge, an adapter per protocol (Strategy) turns a message into one canonical result. The vendor dialect is
  configuration of that Strategy. The mapping key is the test code with its specimen and unit, never the code alone.

## 1. The legacy path: CLSI LIS01 and LIS02 (formerly ASTM E1381 and E1394)

### Lineage and status

- ASTM E1381 became CLSI LIS01 and ASTM E1394 became CLSI LIS02, as vendor manuals state when they cite them
  ([Beckman Coulter DxH 500 host transmission manual](https://www.beckmancoulter.com/download/file/wsr-196031/B38989AD?type=pdf),
  chapter 1 "Data Link Layer" and chapter 3 introduction;
  [Quidel Triage MeterPro data interface](https://connectme.quidel.com/files/DI5507000EN00.pdf), first page;
  [Genaux, message formats](https://twgenaux.github.io/MessageFormats/MessageFormats)).
- LIS01-A2 (second edition, 2008) covers the low-level transfer over serial lines and, since that edition, TCP/IP.
  LIS02-A2 (second edition, 2004) covers the message content. CLSI keeps both as archived documents: no longer
  reviewed, still technically valid, and recognized by the FDA
  ([CLSI LIS01](https://clsi.org/shop/standards/lis01/), [CLSI LIS02](https://clsi.org/shop/standards/lis02/)).
- Vendors still ship to these documents: a 2020 Beckman Coulter hematology manual (PN B38989AD, v3) cites LIS01-A2
  for the data link and LIS02-A2 for records, and a 2019 Quidel point-of-care meter manual (DI5507000EN00) cites
  LIS1-A and LIS2-A (same two manuals).

### Low level (LIS01, ASTM E1381)

From the Beckman DxH 500 manual, chapter 1, which implements LIS01-A2:

- Three phases. Establishment: the sender sends ENQ; the receiver answers ACK (ready), NAK (busy, retry later) or ENQ
  (both sides want to send: line contention, and the instrument wins). Transfer: the message goes in frames, each
  acknowledged. Termination: EOT returns the line to neutral.
- A frame is STX, a frame number, the text, then ETB (more frames follow) or ETX (last frame), a two-character
  hexadecimal checksum and CR LF. The frame number is one ASCII digit, 1 for the first frame, counting modulo 8. The
  checksum is the sum modulo 256 of the characters from the frame number through ETB or ETX.
- The receiver rejects a frame with a bad checksum or an unexpected frame number, and the sender retransmits it.
  Timers of 15 to 30 seconds guard each wait, and six failures abort the attempt.
- Over TCP/IP the instrument is the client, the LIS host is the server, and the same three-phase data link runs on
  the socket.
- The python-astm library implements the same session (ENQ, frames with checksum, EOT, timeout) over sockets
  ([python-astm protocol docs](https://python-astm.readthedocs.io/en/latest/protocol.html)).

LOINCForge does not implement this layer: physical connectivity and framing are out of scope (issue #3 "Out of
scope"). An adapter receives the records after framing is removed.

### Records (LIS02, ASTM E1394)

- A message runs from a Header record to a Terminator record. Records nest: Header (H) > Patient (P) > Order (O) >
  Result (R), with Comment (C) records attached to the record above and Manufacturer (M) records for vendor data; a
  Query (Q) record asks the host for orders, and Scientific (S) records also exist
  ([Beckman manual](https://www.beckmancoulter.com/download/file/wsr-196031/B38989AD?type=pdf), chapter 3 record
  list; [python-astm protocol docs](https://python-astm.readthedocs.io/en/latest/protocol.html), record flow).
- The Header declares the delimiters right after the `H`: field, repeat, component and escape. The common choice is
  `|\^&`, and escape sequences use the escape character (`&F&` for the field delimiter, and so on)
  ([Genaux](https://twgenaux.github.io/MessageFormats/MessageFormats), "Escape Sequences").
- Fields are addressed by position, written `R.3` for the third field of a Result record
  ([Genaux](https://twgenaux.github.io/MessageFormats/MessageFormats), notation section). The ones that matter here:

| Field | Content |
|---|---|
| H.5 | sender: instrument name, often with model, software version and serial as components |
| H.12, H.13, H.14 | processing ID (P production, T test...), version, message date and time |
| P.3 | practice-assigned patient ID; P.6 name, P.8 birthdate, P.9 sex |
| O.3 | specimen ID (the tube barcode) |
| O.5 | universal test ID of the ordered tests |
| O.16 | specimen descriptor (specimen type) |
| O.26 | report type (for example final results) |
| R.3 | universal test ID of the result: where the vendor test code sits |
| R.4, R.5, R.6 | value, units, reference range, all as text |
| R.7 | abnormal flag (L, H, N, A in the Quidel manual's reading of the standard) |
| R.9 | result status (for example F final) |
| R.11, R.13, R.14 | operator, date and time completed, instrument ID |

Sources for the table: [Genaux](https://twgenaux.github.io/MessageFormats/MessageFormats) (header, patient, order and
result tables), [Quidel MeterPro](https://connectme.quidel.com/files/DI5507000EN00.pdf) (result record 10.1.x and the
flag values allowed), [Beckman manual](https://www.beckmancoulter.com/download/file/wsr-196031/B38989AD?type=pdf)
(tables 3.2 to 3.9).

## 2. The current path: IHE LAW on HL7 v2.5.1

### What LAW is

- LAW is a profile of the IHE Pathology and Laboratory Medicine (PaLM) domain. It covers the "Analytical Work Order
  Step" (AWOS): one test or panel to run on one specimen, between an **Analyzer** (the IVD device) and an **Analyzer
  Manager** (a LIS or a laboratory automation system). Patient and QC specimens are in scope; point-of-care testing is
  not ([IHE PaLM TF-1, Rev. 11.0, 2024-04-08](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol1.pdf),
  section 5).
- The current text is Revision 11.0 Final Text of April 2024 ([IHE PaLM domain page](https://profiles.ihe.net/PaLM/);
  title pages of TF-1 and TF-2b). The IHE wiki page still says "Trial Implementation" and points to a 2012
  supplement; it was last edited in 2017 and is stale
  ([IHE wiki, LAW](https://wiki.ihe.net/index.php/Laboratory_Analytical_Workflow_Profile)).
- LAW came from the IVD Industry Connectivity Consortium (IICC), built with IHE, on HL7 v2.5.1 with some elements
  pre-adopted from v2.7 to v2.9 ([IICC technical overview, 2014](https://wiki.ihe.net/uploads/7/7d/IICCTechnical_Overview.pdf)).

### Transactions

| Transaction | Direction | HL7 messages | Purpose |
|---|---|---|---|
| LAB-27 Query for AWOS | Analyzer → Analyzer Manager | `QBP^Q11` / `RSP^K11` | analyzer asks for the work on a specimen it just recognized |
| LAB-28 AWOS Broadcast | Analyzer Manager → Analyzer | `OML^O33` / `ORL^O34` | manager sends new or cancelled work orders; the analyzer accepts or refuses |
| LAB-29 AWOS Status Change | Analyzer → Analyzer Manager | `OUL^R22` / `ACK^R22` | analyzer sends results and status of the work order |

Source: [IHE PaLM TF-2b, Rev. 11.0](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf),
sections 3.27 to 3.29; [IICC overview](https://wiki.ihe.net/uploads/7/7d/IICCTechnical_Overview.pdf).

- An Analyzer Manager must support all three. An analyzer with a fixed menu may support only LAB-29
  (unidirectional). A bidirectional analyzer uses query mode by default and may be set to broadcast mode, never both
  ([TF-1](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol1.pdf), 5.1 and table 5.1-1).
- A basic set of fields is mandatory and enough to exchange orders and results with little configuration. Options
  (patient demographics, reruns, reflex, dilutions, pooling, specimen details, mass spectrometry...) add enhanced
  fields, and vendors must publish which options they support
  ([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), 2.2.4;
  [TF-1](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol1.pdf), table 5.2-1).

### The result message (LAB-29, `OUL^R22`)

From [TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), 3.29 and appendix C:

- Structure: MSH, an optional patient group, then one or more SPECIMEN groups: SPM, a CONTAINER group (SAC), and
  ORDER groups (OBR, ORC, optional TQ1, then RESULT groups of OBX with optional TCD, INV and NTE). If the patient is
  known, the whole message is about one patient.
- Specimen: the container identifier (SAC-3) is mandatory; the specimen ID in SPM-2 needs the specimen-details
  option. SPM-4 carries the specimen type and SPM-11 the role (P patient, Q control, L pooled).
- Order: OBR-2 carries the AWOS ID the manager assigned; OBR-4 the ordered test; ORC-1 is `SC` and ORC-5 the status
  (`CM` when all observations are done).
- Result (OBX): OBX-3 the observation ID; OBX-4 the run number; OBX-5 the value; OBX-6 the unit; OBX-8 the
  interpretation codes; OBX-11 the status (`F` final candidate, `R` other runs kept for traceability, `C` correction,
  `X` no result, `P` preliminary); OBX-16 the operator; OBX-18 the device; OBX-19 the analysis time; OBX-29 the
  observation type (pre-adopted).
- Device: OBX-18 repeats. The first repeat holds model and manufacturer (with an optional UDI), the second the serial
  number, later repeats vendor or site details (appendix B.2).
- Vocabulary: LAW recommends LOINC (coding system `LN`) or JLAC10 (`JC10`) in OBX-3, OBR-4 and TCD-1, and allows
  vendor-defined (`99zzzz`) and local (`99zzz`) codes. OBX-3 may carry up to three codes at once (identifier,
  alternate, second alternate), told apart by their coding system names. When LOINC is not used, the vendors must
  coordinate the test and result mappings (2.2.4 and 2.3.1).
- Units: UCUM in OBX-6, with the UCUM code, a human-readable text and the system `UCUM`. LAW accepts that some units
  cannot be UCUM, such as user-defined assays and legacy assays; those travel as text only (2.3.2).

### Transport and acknowledgements

- LAW uses MLLP connections: two of them for a bidirectional analyzer, one carrying LAB-27 and LAB-29 from the
  analyzer, one carrying LAB-28 from the manager. Connections may be persistent or opened per transaction
  ([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), B.6).
- MLLP wraps each message in a start block (0x0B, ASCII VT) and an end block (0x1C, ASCII FS) followed by a carriage
  return ([Microsoft BizTalk HL7 accelerator, "Block Characters"](https://learn.microsoft.com/en-us/biztalk/adapters-and-accelerators/accelerator-hl7/configuration-parameters-for-send-and-receive-adapters)).
- MSH-15 is always `NE` and MSH-16 always `AL`: no accept acknowledgements, always an application acknowledgement.
  MSH-18 names the character set, and every LAW actor must support `UNICODE UTF-8`. MSH-21 names the transaction,
  such as `LAB-29^IHE` ([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), C.4).

### Where ORU^R01 and OUL^R22 fit

- `OUL^R22` is specimen-centric: results grouped under specimen and container. LAW uses it between analyzer and
  Analyzer Manager ([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), 3.29).
- `ORU^R01` is the classic result message the LIS sends onward, to an EHR or to public health. The US electronic
  laboratory reporting guide uses it, requires LOINC in OBX-3 unless no LOINC code exists yet, UCUM units in OBX-6,
  and OBX-17 (method) when the LOINC code is methodless. It also carries up to three codes for one test (facility
  local, intermediary local, standard), because intermediaries remap codes and the receiver needs to trace mapping
  errors ([HL7 v2.5.1 IG: Electronic Laboratory Reporting to Public Health, R1, 2010](https://portal.ct.gov/-/media/Departments-and-Agencies/DPH/dph/infectious_diseases/ELR/V251IGLBLABRPTPHR1INFORM2010FEBpdf.pdf?la=en),
  table 4-1, OBX segment table, and data type notes).
- So the two directions differ: the instrument side (`OUL^R22`, ASTM) usually carries vendor codes; the LIS-to-EHR
  side (`ORU^R01`) is where LOINC is required. LOINCForge's mapping sits in between.

## 3. Middleware, instrument managers and point of care

- Middleware is software between the analyzers and the LIS. In a tertiary care hematology lab, Data Innovations
  Instrument Manager connects a Sysmex line, a CellaVision slide system and a coagulation analyzer to a Sunquest LIS.
  It holds the autoverification rules, reflex smear review, reruns, delta checks, critical values and QC holds, and
  the lab writes and maintains those rules itself instead of waiting for LIS changes. The authors report 97.2% and
  88.3% autoverification for CBC and CBC with differential, and name the costs: servers, interfaces, training, and a
  build and validation that take time and skill ([Customized middleware experience, J Pathol Inform 2022,
  PMC9577123](https://pmc.ncbi.nlm.nih.gov/articles/PMC9577123/), methods, table 1, discussion).
- Some instruments have no vendor interface at all. A lab with mass spectrometry instruments built a file-transfer
  utility to the LIS instrument manager; the LIS vendor configured the parsing driver, QC handling and analyzer alias
  tables, and the LIS group validated the interface and trained staff. Manual entry had taken about 20 seconds per
  sample ([Blank and Virji, J Pathol Inform 2011, PMC3049252](https://pmc.ncbi.nlm.nih.gov/articles/PMC3049252/)).
- In LAW terms, middleware is an Analyzer Manager towards the analyzers
  ([IICC overview](https://wiki.ihe.net/uploads/7/7d/IICCTechnical_Overview.pdf), actors slide).
- Point of care: CLSI POCT01-A2 (2006, archived but valid) connects point-of-care devices to data concentrators and on
  to the LIS or HIS, with HL7 v2.4 as the exchange to clinical systems and IrDA or TCP/IP as transports
  ([CLSI POCT01](https://clsi.org/shop/standards/poct01/)). Its device messages are Unicode XML: one group built an
  open-source POCT1-A listener for an i-STAT Alinity on a Raspberry Pi, and notes that vendor integration layers are
  often proprietary and paid ([J Pathol Inform 2022, PMC9576979](https://pmc.ncbi.nlm.nih.gov/articles/PMC9576979/)).
  POCT data managers are middleware too, ideally bidirectional so they can push lot and operator lists back to the
  devices ([Fung, Pract Lab Med 2020, PMC7649638](https://pmc.ncbi.nlm.nih.gov/articles/PMC7649638)). LOINCForge
  treats POCT like any other source: what matters is the test code that reaches the LIS.

## 4. Where a test's identity lives

| Item | ASTM (LIS02) | HL7 v2.5.1 LAW (`OUL^R22`) | HL7 v2.5.1 `ORU^R01` (LIS → EHR) |
|---|---|---|---|
| Test code | R.3, often 4th component (`^^^GLU`); vendor-defined | OBX-3, with coding system; vendor `99zzzz`, local `99zzz`, or `LN` | OBX-3, local and LOINC in the same field (alternates) |
| Ordered test | O.5 | OBR-4 | OBR-4 |
| Units | R.5, free text | OBX-6, UCUM when possible | OBX-6, UCUM in public health guides |
| Specimen | O.16 descriptor, free text or vendor code | SPM-4 (HL7 table 0487), container in SAC-3 | SPM-4 |
| Method | implied by the vendor code | implied by the vendor code | OBX-17 when the LOINC is methodless |
| Device | H.5, R.14 | OBX-18 (model, manufacturer, serial, UDI) | OBX-18 if present |

Sources: sections 1 and 2 above.

### LIVD: the vendor's own map to LOINC

- LIVD ("LOINC for In Vitro Diagnostic tests") is an IICC format in which manufacturers publish suggested LOINC codes
  for their tests. Version 2.0 is a PDF specification with an Excel table format
  ([IICC LIVD specification](https://ivdconnectivity.org/livd-specification/)). HL7 has a FHIR implementation guide
  for it, still a ballot (`1.0.0-ballot`, January 2024) with no official version published
  ([HL7 LIVD IG](https://hl7.org/fhir/uv/livd/2024Jan/index.html)).
- A LIVD row names the device (manufacturer, model, UDI device identifier and its type), the test (vendor analyte code,
  name, reference ID), the mapping context (vendor specimen description, result description, comment) and the
  suggested LOINC with its axes ([LIVD IG, definitions](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html)).
  The vendor analyte code is the vendor's transmission code for automated tests, and the device UID type follows LAW's
  OBX-18 ([same page](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html)).
- In FHIR, a LIVD publication is a Bundle of type `collection` with a catalog Composition, DeviceDefinition,
  ObservationDefinition and a ConceptMap from vendor code to a value set of LOINC codes
  ([LIVD IG, mapping](https://hl7.org/fhir/uv/livd/2024Jan/general-mapping.html)).
- One vendor test can map to several LOINC codes depending on result or specimen (serum glucose in mass or substance
  concentration; urine albumin in 24-hour or random urine)
  ([LIVD IG, concepts](https://hl7.org/fhir/uv/livd/2024Jan/general-concepts.html)). The vendor specimen and result
  descriptions in each LIVD row are there for a person to pick the right code, not for machine parsing
  ([LIVD IG, definitions](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html)).
- CDC distributes LIVD files for SARS-CoV-2, Mpox, HIV, Lyme and Hantavirus tests. An asterisk marks a code the
  manufacturer did not verify ([CDC LIVD test code mapping](https://cdc.gov/laboratory-systems/php/livd-test-codemapping)).
- In a study of five US medical centers and three manufacturers, 136 of the 331 tests available in the LIVD files
  (41%) were coded by the centers with a LOINC code different from the LIVD suggestion. The causes included 24-hour
  against random urine, quantitative against qualitative, methodless codes, and mass against molar units; the authors
  conclude LIVD alone does not deliver interoperability
  ([JAMIA 2022;29(8):1372-1380, PMC9277627](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627)).

## 5. Vendor dialects: what changes between instruments

Compared across two published manuals and the LIS02 layout, ASTM dialects change:

| What changes | Example | Source |
|---|---|---|
| Delimiters | `H\|\^&` (common) against `H\|\!~` (component `!`, escape `~`) | [Beckman](https://www.beckmancoulter.com/download/file/wsr-196031/B38989AD?type=pdf) header example; [Quidel](https://connectme.quidel.com/files/DI5507000EN00.pdf) examples |
| Test code position | `!!!HGB` (4th component) against bare `CKMB` (1st component) | Beckman result example; Quidel result example |
| Field offsets | Beckman lists a dilution field after units, so operator, completion time and instrument ID land one position later than in LIS02 | Beckman table 3.7 and its example record |
| Value format | Value with a flag component (`15.14! `); values padded with leading spaces (` 1.7`) | Beckman; Quidel |
| Reference range format | `0.0 to 4.3` against `5.0^ 50.0` | Quidel examples |
| Flag field | A 16-bit result-settings word as a second component after the flag (`N^09B7`) | Quidel result record notes |
| Version string | `LIS2-A2` against a vendor value (`LIS8`) in H.13 | Beckman; Quidel |
| Frame size | 247 characters commonly, but Beckman allows frames up to 64,000 characters | Beckman chapter 1; see [Not verified](#not-verified) |
| Vendor records | M records for histograms and dataplots; comment records for research-use tests | Beckman chapter 3 |

In LAW, the profile fixes positions and delimiters, so the dialect shrinks to: the coding system names for vendor
and local codes, which options the analyzer supports, non-UCUM units, interpretation codes beyond the HL7 subset, and
the meaning of OBX-4 grouping, which vendors must agree on
([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), 2.2.4, 2.3.2, C.7).

**Code or configuration.** What changes the grammar is code: one Strategy per protocol (ASTM records, HL7 v2
segments). What changes positions, delimiters and value conventions inside a protocol is configuration of that
Strategy: a dialect profile per instrument model. Everything in the table above fits a profile: delimiters (or "read
from the header"), the component index of the test code, a field-offset map, trimming and number parsing, the
reference-range pattern, the flag map, and a unit-string-to-UCUM table. A truly new grammar (for example a
proprietary non-ASTM text format) is a new Strategy.

## 6. How a lab buys and runs this

- The LIS or middleware vendor supplies a driver for the analyzer model and configures it with its alias tables; the
  lab's LIS team validates the interface and trains the staff; analyzer driver changes go back to the vendor
  ([PMC3049252](https://pmc.ncbi.nlm.nih.gov/articles/PMC3049252/); [PMC9577123](https://pmc.ncbi.nlm.nih.gov/articles/PMC9577123/)).
- The lab owns the rules: autoverification, reflex and delta checks live in middleware or the LIS and are maintained
  by lab staff; CLSI AUTO10 and AUTO15 are the templates for building and validating them
  ([PMC9577123](https://pmc.ncbi.nlm.nih.gov/articles/PMC9577123/);
  [autoverification in biochemistry, PMC9344865](https://pmc.ncbi.nlm.nih.gov/articles/PMC9344865)).
- Each analyzer model has its own interface manual and options. LAW's goal is that a conformant analyzer and manager
  exchange orders and results "with minimal configuration", with mapping coordination needed only when LOINC is not
  used ([TF-2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf), 2.2.4).
- What goes wrong, from the sources above: test codes mapped to a LOINC other than the vendor's suggestion (136 of
  331 LIVD-covered tests in five centers, [PMC9277627](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627)); unit strings that are not UCUM (LAW 2.3.2);
  dialect drift between analyzer models and software versions (section 5); results from extra runs that must not be
  reported (OBX-11 `R`); intermediaries that remap codes and lose the trail (ELR guide, triplet codes); no vendor
  interface at all ([PMC3049252](https://pmc.ncbi.nlm.nih.gov/articles/PMC3049252/)).
- Time and cost per interface: no primary source found; see [Not verified](#not-verified).

## 7. Synthetic samples

`samples/instruments/` holds one small synthetic message per protocol, each with a sibling `.md` that labels every
field it uses. The vendor, devices, lab and patient are fictional, and no LOINC content appears: it stays out of git
(ADR 006, which superseded ADR 004).

| File | Protocol | Shows |
|---|---|---|
| `astm-e1394-chemistry-result.astm` | LIS02-A2 records | analyzer → LIS upload, vendor codes in R.3 |
| `hl7v251-law-oul-r22-chemistry-result.hl7` | IHE LAW LAB-29, `OUL^R22` | analyzer → Analyzer Manager, vendor codes `99ACME`, UCUM, OBX-18 |
| `hl7v251-oru-r01-chemistry-result.hl7` | HL7 v2.5.1 `ORU^R01` | LIS → EHR, local pt-BR codes, no LOINC yet |

All three carry the same three results (glucose, creatinine, a high potassium), so a test can check that each adapter
produces the same canonical results.

## 8. The canonical result model the adapters should produce

One `InstrumentResult` per reported observation. Names are proposals for the Instruments context; the types live in
the domain, free of HL7 or ASTM types (ADR 002, anti-corruption layer).

| Element | ASTM | LAW `OUL^R22` | `ORU^R01` | Notes |
|---|---|---|---|---|
| `Source` | protocol + H.5 | protocol + MSH-3/4 | protocol + MSH-3/4 | plus the dialect profile used |
| `MessageId` | H.3 or derived | MSH-10 | MSH-10 | for idempotent import |
| `Device` (manufacturer, model, serial, UDI) | H.5, R.14 | OBX-18 repeats | OBX-18 | optional |
| `SpecimenRef` | O.3 | SAC-3 (or SPM-2) | SPM-2 | opaque ID, never interpreted |
| `SpecimenType` (code, system, text as sent) | O.16 | SPM-4 | SPM-4 | part of the mapping key |
| `OrderedTest` (code, system, text) | O.5 | OBR-4 | OBR-4 | |
| `LocalTest` (code, system, text) | R.3 per dialect | OBX-3 identifier triplet | OBX-3 | the vendor or local code to map |
| `CodesAlreadyPresent` | none | OBX-3 alternates | OBX-3 alternates | a LOINC sent by the device is a candidate, not a decision |
| `Value` (raw text, type, parsed number, comparator) | R.4 | OBX-2, OBX-5 | OBX-2, OBX-5 | keep the raw text |
| `Unit` (raw text, UCUM if valid) | R.5 | OBX-6 | OBX-6 | part of the mapping key |
| `ReferenceRange` (raw text) | R.6 | OBX-7 | OBX-7 | |
| `Interpretation` (normalized flags) | R.7 via flag map | OBX-8 | OBX-8 | HL7 table 0078 subset |
| `Status` (final, preliminary, corrected, not reportable, no result) | R.9 | OBX-11 | OBX-11 | `R` runs never become reportable |
| `Run` | n/a | OBX-4 | OBX-4 | |
| `AnalyzedAt` | R.13 | OBX-19 | OBX-19 | |
| `Position` | record index and field | segment index and field | segment index and field | for errors and audit |

What the model leaves out on purpose: patient name, birthdate, sex and IDs. The adapter reads them only to skip them
or to keep an opaque subject reference if a later feature needs one. Mapping does not need patient data, and keeping
it out of the domain keeps LGPD and HIPAA scope small.

The mapping key for an instrument result is `(tenant, source dialect or catalog, LocalTest code and system,
SpecimenType, Unit)`. The code alone is not enough: the same vendor code can need a different LOINC by specimen or
unit (section 4).

## Implications for LOINCForge

1. **Two Strategies, many profiles.** #30 (HL7 v2) and #31 (ASTM) each register one reader in the existing registry;
   instrument models differ by a dialect profile (configuration), not by a class. A new class appears only for a new
   grammar.
2. **Canonical result first.** Both readers emit the model in section 8, so the mapping and FHIR steps (#29) never
   see HL7 or ASTM. The samples in `samples/instruments/` are the shared fixtures, and all three must yield the same
   three results.
3. **The mapping key includes specimen and unit.** This matches the `LocalTest` of #19 (code, name, specimen, unit,
   method) and the specimen and unit checks in #22's Specification. Instrument results look up approved mappings by
   that key.
4. **LIVD is a prior, never an auto-accept.** With 136 of 331 LIVD-covered tests coded differently in five medical
   centers, and unverified codes marked in CDC files, a LIVD suggestion enters as a ranked candidate with its source
   shown, and ADR 005's policy still decides (#32). LIVD rows also need specimen and result description to pick
   between codes.
5. **A LOINC already in the message is a candidate.** LAW and ORU^R01 can carry LOINC alternates in OBX-3. Treat it
   like LIVD: evidence for the ranker, shown in review, not a decision.
6. **Units need a UCUM step.** ASTM units are free text, and LAW allows non-UCUM units. A per-profile unit table plus
   UCUM validation (the `UcumUnit` value object) is needed before the unit can join the mapping key.
7. **Patient data stops at the adapter.** The canonical model holds no demographics. This keeps the instrument phase
   inside the privacy promise of the MVP.
8. **Out of scope stays out.** No LIS01 framing, no MLLP listener, no LAB-27/LAB-28 order flow: LOINCForge reads
   results that some other system already received.

### Follow-up issues proposed

For the orchestrator to create or edit, with Kauã's approval:

- **Edit #30** (HL7 v2 reader): add to scope the canonical model of section 8, OBX-3 triplet handling with coding
  system names (`LN`, `99zzzz`, `99zzz`), OBX-4 runs and OBX-11 `R`/`X` handling, OBX-18 device, UTF-8 and MSH-21;
  acceptance: both HL7 samples in `samples/instruments/` produce the same canonical results as the ASTM sample.
- **Edit #31** (ASTM reader): add the dialect profile (delimiters from H.2, test-code component index, field-offset
  map, value trimming, reference-range pattern, flag map, unit table); acceptance: a second synthetic dialect sample
  (fictional vendor, Beckman-like delimiters and offsets) parses with a profile change and no code change.
- **Edit #32** (LIVD import): key LIVD candidates by device (manufacturer, model, UDI) plus vendor analyte code, carry
  the specimen and result descriptions to the review screen, and keep CDC's unverified-code marker as a lower-weight
  prior; never auto-accept on LIVD alone.
- **Edit #15** (LIVD eval set): use the vendor specimen and result descriptions as part of each eval item, and report
  separately the items where one vendor code maps to several LOINC codes.
- **New, phase 4** `feat(core): instrument dialect profiles and unit normalization to UCUM`: the profile schema shared
  by #30 and #31, stored per tenant and instrument model, with a unit-string-to-UCUM table and validation; depends on
  #19. It can also be folded into #31 if the orchestrator prefers fewer issues.

## Not verified

- The LIS01 standard frame limit of 247 characters (240 of text) appears in third-party copies of vendor manuals
  (for example a [Roche cobas c 311 host interface manual on SlideShare](https://www.slideshare.net/slideshow/cobas-c311-himv13enintranet/44454691));
  the standard itself was not read, and Beckman's manual allows 64,000.
- The exact LIS02 field numbering for every record: the table in section 1 matches three vendor documents and a
  third-party write-up, not the paid standard.
- Time and cost per instrument interface: only vendor marketing pages quote figures, so none are used here.
- CAP checklist requirements for interface validation (GEN.48500): the CAP pages refuse automated reading.
- Whether CLSI published LAW as standard AUTO16, as an IICC deck planned: not confirmed.
- loinc.org pages were not needed for this topic.

## Sources

- IHE PaLM Technical Framework, Rev. 11.0 Final Text, 2024-04-08:
  [Vol. 1](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol1.pdf),
  [Vol. 2b](https://www.ihe.net/uploadedFiles/Documents/PaLM/IHE_PaLM_TF_Vol2b.pdf),
  [domain page](https://profiles.ihe.net/PaLM/), [wiki (stale)](https://wiki.ihe.net/index.php/Laboratory_Analytical_Workflow_Profile)
- [IICC technical overview, 2014](https://wiki.ihe.net/uploads/7/7d/IICCTechnical_Overview.pdf) ·
  [IICC LIVD specification](https://ivdconnectivity.org/livd-specification/)
- HL7 LIVD FHIR IG 1.0.0-ballot: [home](https://hl7.org/fhir/uv/livd/2024Jan/index.html),
  [concepts](https://hl7.org/fhir/uv/livd/2024Jan/general-concepts.html),
  [definitions](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html),
  [mapping](https://hl7.org/fhir/uv/livd/2024Jan/general-mapping.html)
- [HL7 v2.5.1 IG: Electronic Laboratory Reporting to Public Health, R1 (2010)](https://portal.ct.gov/-/media/Departments-and-Agencies/DPH/dph/infectious_diseases/ELR/V251IGLBLABRPTPHR1INFORM2010FEBpdf.pdf?la=en)
- CLSI catalog: [LIS01](https://clsi.org/shop/standards/lis01/), [LIS02](https://clsi.org/shop/standards/lis02/),
  [POCT01](https://clsi.org/shop/standards/poct01/)
- Vendor manuals: [Beckman Coulter DxH 500 host transmission manual](https://www.beckmancoulter.com/download/file/wsr-196031/B38989AD?type=pdf),
  [Quidel Triage MeterPro data interface](https://connectme.quidel.com/files/DI5507000EN00.pdf)
- [Genaux, message formats](https://twgenaux.github.io/MessageFormats/MessageFormats) ·
  [python-astm](https://python-astm.readthedocs.io/en/latest/protocol.html) ·
  [Microsoft BizTalk HL7 accelerator, MLLP block characters](https://learn.microsoft.com/en-us/biztalk/adapters-and-accelerators/accelerator-hl7/configuration-parameters-for-send-and-receive-adapters)
- [CDC LIVD test code mapping](https://cdc.gov/laboratory-systems/php/livd-test-codemapping)
- Papers: [PMC9277627](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627),
  [PMC9577123](https://pmc.ncbi.nlm.nih.gov/articles/PMC9577123/),
  [PMC3049252](https://pmc.ncbi.nlm.nih.gov/articles/PMC3049252/),
  [PMC9576979](https://pmc.ncbi.nlm.nih.gov/articles/PMC9576979/),
  [PMC7649638](https://pmc.ncbi.nlm.nih.gov/articles/PMC7649638),
  [PMC9344865](https://pmc.ncbi.nlm.nih.gov/articles/PMC9344865)

LOINC® is a registered trademark of Regenstrief Institute, Inc. HL7® and FHIR® are registered trademarks of Health
Level Seven International. IHE® is a registered trademark of IHE International, Inc.

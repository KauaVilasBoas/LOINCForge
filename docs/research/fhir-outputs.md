# FHIR outputs and the Brazilian and US profiles

Issue: [#4](https://github.com/KauaVilasBoas/LOINCForge/issues/4) · Researched: 2026-12-14 · Feeds: #28, #29

Phase 3 exports a `ConceptMap` per catalog version, offers `$translate`, and turns local results into LOINC-coded
`Observation` resources. This file picks the FHIR version, the profiles and the validators. FHIR and HL7 texts are
summarized in our own words; claims we could not check are listed under [Not verified](#not-verified).

## Summary

- **Version: FHIR R4 (4.0.1).** Every target we care about is on R4: the RNDS guide, US Core 9.0.0 and the HL7 LIVD
  guide. R5 improves `ConceptMap`, but R5 is a trial-use release and R6 is still in ballot.
- **Profiles:** base R4 `ConceptMap` (no profile needed) and an R4 `$translate`; for `Observation`, the US Core
  Laboratory Result Observation profile for the US output, and the RNDS lab result profile for Brazil once its REL v4
  version is published. The local code always travels as a second coding next to LOINC.
- **Validators:** Firely's open-source validator inside the .NET tests, and the HL7 FHIR validator CLI as the CI gate on
  exported examples. A HAPI FHIR container stays for one integration test and the demo, not as the validator.

## 1. FHIR R4, R5 and R6

### Releases

- Published versions: R4 is 4.0.1 (normative and trial-use content), R4B is 4.3.0 (trial-use changes only), R5 is
  5.0.0 (trial use) ([HL7 FHIR versions](https://hl7.org/fhir/versions.html)). R4 pages were generated in November 2019
  and R5 pages in March 2023 (page footers of the R4 and R5 resource pages linked below).
- R6 is in ballot: the current ballot build is 6.0.0-ballot5, labelled the second full ballot
  ([R6 ballot ConceptMap](https://hl7.org/fhir/6.0.0-ballot5/conceptmap.html)). No publication date is stated on the
  pages read.

### ConceptMap

| Aspect | R4 | R5 |
|---|---|---|
| Status | maturity 3, trial use | maturity 3, trial use |
| Map quality | `target.equivalence`, 10 codes (relatedto, equivalent, equal, wider, subsumes, narrower, specializes, inexact, unmatched, disjoint) | `target.relationship`, 5 codes (related-to, equivalent, source-is-narrower-than-target, source-is-broader-than-target, not-related-to); "unmatched" became `noMap` |
| Scope | `source[x]`, `target[x]` (uri or ValueSet) | renamed `sourceScope[x]`, `targetScope[x]` |
| New | | `property`, `additionalAttribute`, `valueSet` on elements and targets, `dependsOn.attribute` |

Sources: [R4 ConceptMap](https://hl7.org/fhir/R4/conceptmap.html) (4.10), [R5 ConceptMap](https://hl7.org/fhir/R5/conceptmap.html)
(4.10, implementation note on changes). The R6 ballot marks ConceptMap normative and adds `allowedRelationship`
([R6 ballot ConceptMap](https://hl7.org/fhir/6.0.0-ballot5/conceptmap.html), note to balloters).

### $translate

- R4 inputs: `url`, `conceptMap`, `code` + `system` (+ `version`), `coding`, `codeableConcept`, `source`, `target`,
  `targetsystem`, `dependency`, `reverse`. Output: `result`, `message`, and `match` parts with `equivalence`,
  `concept` and `source` ([R4 $translate](https://hl7.org/fhir/R4/conceptmap-operation-translate.html)).
- R5 renames the inputs (`sourceCode`, `sourceCoding`, `sourceCodeableConcept`, `targetCode`..., `sourceScope`,
  `targetScope`, `targetSystem`), drops `reverse` in favour of target-side inputs, and returns `match.relationship`
  ([R5 $translate](https://hl7.org/fhir/R5/conceptmap-operation-translate.html)).
- Both run at `[base]/ConceptMap/$translate` and `[base]/ConceptMap/[id]/$translate`, and `result` is true only when a
  match is not a "no relationship" one (same two pages).

### Observation and DiagnosticReport

- `Observation` is normative since R4 and stays normative in R5. R5 adds trial-use elements useful for labs:
  `triggeredBy` (reflex, repeat, re-run), `instantiates[x]` (link to an `ObservationDefinition`), `bodyStructure`,
  `referenceRange.normalValue`, and `valueAttachment` ([R4 Observation](https://hl7.org/fhir/R4/observation.html),
  [R5 Observation](https://hl7.org/fhir/R5/observation.html)).
- `DiagnosticReport` is maturity 3, trial use, in both. R5 adds `note`, `supportingInfo`, `study` and `composition`,
  widens the status codes, and drops `imagingStudy`
  ([R4 DiagnosticReport](https://hl7.org/fhir/R4/diagnosticreport.html), [R5 DiagnosticReport](https://hl7.org/fhir/R5/diagnosticreport.html)).

### Who is on which version

| Target | FHIR version | Source |
|---|---|---|
| RNDS (Brazil) | 4.0.1 | [RNDS FHIR artifacts](https://rnds-fhir.saude.gov.br/artifacts.html), page header and footer |
| US Core 9.0.0 | 4.0.1 | [US Core home](https://hl7.org/fhir/us/core/) |
| HL7 LIVD IG 1.0.0-ballot | 4.0.1 | [LIVD package manifest](https://hl7.org/fhir/uv/livd/2024Jan/package.manifest.json) |

## 2. LIVD and what it implies for a catalog ConceptMap

- The HL7 LIVD guide publishes a manufacturer's map as a `Bundle` of type `collection` with a catalog `Composition`,
  `DeviceDefinition`, `ObservationDefinition` and a `ConceptMap` whose source is the vendor's test code and whose
  targets are LOINC codes ([LIVD IG, mapping](https://hl7.org/fhir/uv/livd/2024Jan/general-mapping.html)).
- One vendor test can map to several LOINC codes by result type or specimen
  ([LIVD IG, concepts](https://hl7.org/fhir/uv/livd/2024Jan/general-concepts.html)); the specimen and result
  descriptions in each row help a person choose
  ([LIVD IG, definitions](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html)).
- The guide is still a ballot (`1.0.0-ballot`, R4), with no official version published
  ([LIVD IG home](https://hl7.org/fhir/uv/livd/2024Jan/index.html)).

What this means for our `ConceptMap` (our conclusion): the same shape works for a lab catalog. Source is the tenant's
local code system for that catalog version, target is LOINC, one `group` per source and target system pair. When a
local code needs different LOINC codes by specimen or unit, R4's `target.dependsOn` can carry that context. We do not
need the LIVD bundle profile for our own export; we read LIVD bundles only as input (#32).

## 3. Brazil: RNDS and the lab result model (REL)

### What exists today

- A REL submission is a FHIR R4 `Bundle` of type `document`: a `Composition` (the REL), a `Condition` (suspected
  diagnosis), an `Observation` (the result) and a `Specimen` ([RNDS guide, computational model](https://rnds-guia.saude.gov.br/docs/rel/mc-rel/),
  sections "Bundle"). There is no `DiagnosticReport`.
- Published profiles: `BRResultadoExameLaboratorial` and `BRDiagnosticoLaboratorioClinico` in versions 2.0 and 3.2.1,
  plus `BRAmostraBiologica` 1.0, and no 4.x profile. The page header reads "1.0.0 - CI Build 076" and its footer
  "Generated 2022-12-14" ([RNDS FHIR artifacts](https://rnds-fhir.saude.gov.br/artifacts.html)).
- The result `Observation` (3.2.1): the exam `code` is 1..1 with a required binding to the RNDS value set of exam
  names, which draws on an RNDS LOINC code system (`BRNomeExameLOINC`, Portuguese displays written by RNDS); a value
  as `Quantity` or as a coded qualitative result; `method` 1..1, mostly free text; `referenceRange.text` 1..1; a
  required `specimen`; the patient identified by CNS or CPF; the lab identified by CNES in `performer`
  ([BRDiagnosticoLaboratorioClinico 3.2.1](https://rnds-fhir.saude.gov.br/StructureDefinition-BRDiagnosticoLaboratorioClinico-3.2.1.html),
  [RNDS information model](https://rnds-guia.saude.gov.br/docs/rel/mi-rel/),
  [BRNomeExameLOINC](https://rnds-fhir.saude.gov.br/CodeSystem-BRNomeExameLOINC.html)).
- Interpretation is mandatory when the result is quantitative (rule RN2), and private labs must use the LOINC exam
  table only ([information model](https://rnds-guia.saude.gov.br/docs/rel/mi-rel/);
  [computational model](https://rnds-guia.saude.gov.br/docs/rel/mc-rel/), "Restrição").
- Scope today: COVID-19 and Mpox only, for clinical labs that run those exams
  ([REL objective](https://rnds-guia.saude.gov.br/docs/rel/objetivo-rel/)).

### What is changing

- LOINC is the national standard for coding lab exams since Portaria GM/MS nº 2.073 of 31 August 2011 (annex,
  chapter II, item 4.7); item 4.2 of the same chapter names HL7 for exam requests and results
  ([Portaria 2.073/2011](https://bvsms.saude.gov.br/bvs/saudelegis/gm/2011/prt2073_31_08_2011.html)).
- A Ministry of Health cooperation agreement with ABRAMED (October 2024 to October 2025) set two goals: translate to
  LOINC the exams of the 41 compulsorily notifiable diseases, and revise the REL model to cover the most frequent lab
  exams. Its diagnosis: only COVID and Mpox results reach the RNDS in LOINC, and not every notifiable exam has a LOINC
  translation yet ([ACT nº 14/2024 work plan](https://www.gov.br/saude/pt-br/acesso-a-informacao/licitacoes-e-contratos/termos-de-cooperacao/2024/act-no-14-2024-seidigi/plano-de-trabalho),
  sections 2, 3 and 6).
- A 2025 Ministry presentation describes REL v4: agreed at the 8th CIT meeting of 2025 (September), it stops being
  disease-specific and represents any lab exam of care or surveillance interest using LOINC and GAL codes (complete
  blood count, influenza PCR and creatinine are given as examples), aims at the 100 most frequent primary-care exams,
  and adds blocks for the reporting professional, the lab's technical lead and an electronic signature. LOINC
  translation for arboviruses comes in two steps, about 204 and about 87 new exams accepted by the RNDS
  ([REL, RAC and teleinterconsultation models, 2025](https://www.gov.br/saude/pt-br/centrais-de-conteudo/apresentacoes/2025/modelos-informacionais-do-rel-rac-e-teleinterconculta.pdf)).
- The legal trail in the same deck: Portaria 1.046/2021 set the integration rules for all labs sending REL (COVID-19),
  and Portaria 883/2022 added Mpox exams (same presentation).

The REL v4 FHIR profile is not on the RNDS artifacts page yet, so what will be mandatory in it is not known (see
[Not verified](#not-verified)).

## 4. United States: USCDI and US Core

- Certified health IT must support USCDI v3 since 1 January 2026, when USCDI v1 expired
  ([45 CFR 170.213](https://www.law.cornell.edu/cfr/text/45/170.213);
  [ONC HTI-1 final rule](https://healthit.gov/regulations/hti-rules/hti-1-final-rule/)).
- US Core 9.0.0 (R4) is the current US Core; its USCDI page maps US Core 6.1.0 to USCDI v3.1, 7.0.0 to v4, 8.0.1 to
  v5 and 9.0.0 to v6, and lists the laboratory elements: tests, values, specimen type, result status, unit, reference
  range, interpretation, specimen identifier, specimen source site, specimen condition acceptability
  ([US Core](https://hl7.org/fhir/us/core/), [US Core USCDI mapping](https://hl7.org/fhir/us/core/uscdi.html)).
- US Core Laboratory Result Observation (9.0.0): category `laboratory`; `code` with an extensible binding where a
  LOINC SHALL be used if the concept exists in LOINC; numeric results in UCUM; coded results preferably in SNOMED CT;
  `status`, `effective[x]`, `value[x]` (or a data-absent reason), `interpretation`, `referenceRange` and `specimen` as
  must-support. Extra codings, such as a local code, are allowed next to LOINC
  ([US Core lab Observation](https://hl7.org/fhir/us/core/StructureDefinition-us-core-observation-lab.html)).
- US Core DiagnosticReport for lab: status, category `LAB`, a code (preferably LOINC), subject, and effective and
  issued times when the report is final or similar; `result` references lab Observations
  ([US Core lab DiagnosticReport](https://hl7.org/fhir/us/core/StructureDefinition-us-core-diagnosticreport-lab.html)).
- US Core Specimen requires `type`, with identifier, source site and condition as USCDI elements
  ([US Core Specimen](https://hl7.org/fhir/us/core/StructureDefinition-us-core-specimen.html)).

## 5. The tools: HAPI FHIR, Firely and the HL7 validator

| Tool | Current release | FHIR versions | License | What we would use |
|---|---|---|---|---|
| HAPI FHIR (Java) | 9.0.1, 2026-12-10 ([releases](https://github.com/hapifhir/hapi-fhir/releases)) | DSTU2 to R5 in the support table, whose last row is 8.2.0 ([versions](https://hapifhir.io/hapi-fhir/docs/getting_started/versions.html)) | Apache-2.0 | JPA server container for one integration test and the demo |
| Firely .NET SDK | 6.10.0, 2026-12-08 ([releases](https://github.com/FirelyTeam/firely-net-sdk/releases), [NuGet Hl7.Fhir.R4](https://www.nuget.org/packages/Hl7.Fhir.R4)) | STU3, R4, R4B, R5 | BSD-3-Clause | model, serialization and Builders in the core |
| Firely validator | Firely.Fhir.Validation.R4 3.7.0 ([NuGet](https://www.nuget.org/packages/Firely.Fhir.Validation.R4)) | R4 (other packages per version) | BSD-3-Clause ([repo](https://github.com/FirelyTeam/firely-validator-api)) | in-process validation in xUnit tests |
| HL7 FHIR validator CLI | 7.0.10, 2026-12-09, `validator_cli.jar` ([releases](https://github.com/hapifhir/org.hl7.fhir.core/releases)) | all published versions | Apache-2.0 ([repo](https://github.com/hapifhir/org.hl7.fhir.core)) | CI gate on exported examples |

- HAPI's JPA server implements `ConceptMap/$translate` and accepts both the R4 and the R5 parameter names
  ([BaseJpaResourceProviderConceptMap.java](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/provider/BaseJpaResourceProviderConceptMap.java)).
  Its validator uses a chain of validation supports, and NPM packages installed in the server are visible to it
  ([instance validator](https://hapifhir.io/hapi-fhir/docs/validation/instance_validator.html),
  [packages](https://hapifhir.io/hapi-fhir/docs/server_jpa/packages.html)). The starter image installs an IG from
  environment variables (`hapi.fhir.implementationguides.<id>.name`, `.version`, `.installMode`)
  ([hapi-fhir-jpaserver-starter](https://github.com/hapifhir/hapi-fhir-jpaserver-starter)).
- Firely's validator needs a resolver for profiles and a terminology service; the documented setup uses a local
  terminology service built on the loaded resources, and fetches the core package from the Simplifier package server
  the first time ([Firely profile validation](https://docs.fire.ly/projects/Firely-NET-SDK/en/latest/validation/profile-validation.html)).
  The validator is not thread-safe: one instance per thread ([firely-validator-api](https://github.com/FirelyTeam/firely-validator-api)).
- The HL7 validator is the jar HL7 uses to validate every published example; it is run as `java -jar` with
  `-version`, `-ig` and `-profile`, and needs a terminology server
  ([R4 validation, "Using the FHIR Validator"](https://hl7.org/fhir/R4/validation.html)). Its 7.0.10 notes say
  tx.fhir.org now refuses some requests with 403 ([releases](https://github.com/hapifhir/org.hl7.fhir.core/releases)).

All three run headless in GitHub Actions with no paid license.

## Recommendation

1. **FHIR R4 (4.0.1), with `Hl7.Fhir.R4`.** The RNDS, US Core and LIVD are all R4; R5 is trial use and R6 unpublished.
   The Builders (ADR 002) keep Firely types out of the domain, so adding an R5 or R6 export later is a new set of
   Builders, not a rewrite.
2. **`ConceptMap` R4, no profile.** One map per catalog version: `url` per tenant catalog, `version` = catalog version,
   `group.source` = the catalog's local code system, `group.target` = `http://loinc.org` with `targetVersion` = the
   LOINC release. Approved mappings use `equivalence` `equivalent` (or `wider`/`narrower` when a reviewer says so);
   "no LOINC applies" uses `unmatched`; pending ones are left out. Decision metadata (who, when, model and LOINC
   versions) stays in the audit trail; the map carries a `target.comment` at most. Per ADR 006, every target keeps
   its official LOINC display name, and `ConceptMap.copyright` carries the LOINC notice.
3. **`$translate` R4 in the core API**, not proxied to HAPI: the core owns tenancy and RLS. Inputs `code` + `system`,
   `coding` or `codeableConcept`, optional `url` and `targetsystem`; output `result` and `match` with `equivalence`.
   An unmapped or pending code returns `result = false` and a message, never a guess.
4. **`Observation`: US Core Laboratory Result Observation 9.0.0 for the US output; the RNDS lab profile for Brazil
   when REL v4's FHIR profile is published.** In both, `code` carries the LOINC coding first and the local coding
   second; value in UCUM; specimen, reference range and interpretation filled when the source has them.
   `DiagnosticReport` only when a report groups results (US Core lab DiagnosticReport); the RNDS uses a document
   `Bundle` instead.
5. **Validation:** Firely.Fhir.Validation.R4 in the core's unit tests (fast, in-process, no Java); the HL7 validator CLI
   in CI on the exported examples, with `-version 4.0.1` and the US Core package (and the RNDS package when used);
   HAPI JPA in a container for the `$translate` integration test and the demo.

## Implications for LOINCForge

1. **ADR proposal.** "FHIR R4 for the exports; Firely validator in tests and HL7 validator in CI" is a significant
   decision. It fits ADR 008 (reserved for this account's wave). The README badge already says R4; the README
   capabilities row says "validated against a HAPI FHIR server" and would change to the two validators.
2. **#28 scope sharpened:** the `ConceptMap` shape and `$translate` contract above, the equivalence codes per decision
   type, and the validators.
3. **#29 scope sharpened:** US Core lab Observation 9.0.0 as the first profile, local code as second coding, UCUM via
   the `UcumUnit` value object, and an explicit "not mapped" result instead of an Observation without LOINC.
4. **Brazil is phase 4, and waits for REL v4's profile.** The current RNDS profile is COVID and Mpox only and limits
   the exam code to an RNDS LOINC subset. When REL v4 is published, a new issue adds the RNDS Builder (document
   `Bundle`, CNS or CPF, CNES), probably with the RNDS package in the validator run.
5. **Terminology in CI.** The HL7 validator checks codes against a terminology server: CI either calls tx.fhir.org
   (network, and some calls are now refused) or runs it without terminology checks. LOINC codes themselves can be
   checked against the pinned release that CI downloads under ADR 006. To decide in #28.
6. **Displays.** RNDS exam displays are Portuguese texts written by RNDS, and the RNDS page does not say they come
   from the official pt-BR LOINC variant. The `ConceptMap` carries the LOINC display of the loaded release; RNDS
   displays belong to the RNDS Builder.

### Follow-up issues proposed

For the orchestrator to create or edit, with Kauã's approval. The proposed issue texts are in the session's delivery
folder:

- **Edit #28** (ConceptMap and `$translate`): R4; the `ConceptMap` shape and equivalence rules of recommendation 2;
  `$translate` R4 contract in the core API; Firely validator in tests and HL7 validator CLI in CI; HAPI container
  only for the `$translate` integration test.
- **Edit #29** (Observation): US Core Laboratory Result Observation 9.0.0; LOINC first and local code second; UCUM;
  "not mapped" reported, never guessed; RNDS moved to a phase 4 issue.
- **New, phase 4** `feat(core): RNDS lab result (REL) export once the REL v4 FHIR profile is published`: document
  `Bundle` with `Composition`, `Observation`, `Specimen` and `Condition` per the RNDS guide; patient by CNS or CPF; lab
  by CNES; validated with the RNDS package. Depends on #29 and on the profile being published.
- **New ADR 008** (in #28, or its own docs issue): FHIR R4 for exports and the validation tooling.

## Not verified

- What REL v4 makes mandatory, and whether its exam binding will still be an RNDS LOINC subset: the profile is not
  published on the RNDS artifacts page, whose guide reads "1.0.0 - CI Build 076", generated 2022-12-14.
- Whether the RNDS 3.2.1 `Observation` requires UCUM: the computational model example sends a unit with no system.
- Part of the RNDS 3.2.1 `Observation` cardinalities above (`method`, `referenceRange`, `performer`) comes from the
  end of a long profile page that was read through a summary, not line by line.
- Whether Portaria 2.073/2011 is still in force on its own or was consolidated (Portaria de Consolidação nº 1/2017
  was not read).
- HAPI's support table stops at release 8.2.0, so R5 support in 9.x is assumed from the earlier rows.
- The HL7 validator's current command-line page (HL7 Confluence) refused automated reading; the options above come
  from the R4 specification's validation page. The Java version it needs and its offline terminology option are
  unchecked.
- Whether a required binding on `Observation.code` in the RNDS profile accepts a second, local coding.
- No loinc.org page was needed for this topic.

## Sources

- HL7 FHIR: [versions](https://hl7.org/fhir/versions.html), [R4 ConceptMap](https://hl7.org/fhir/R4/conceptmap.html),
  [R5 ConceptMap](https://hl7.org/fhir/R5/conceptmap.html), [R6 ballot ConceptMap](https://hl7.org/fhir/6.0.0-ballot5/conceptmap.html),
  [R4 $translate](https://hl7.org/fhir/R4/conceptmap-operation-translate.html),
  [R5 $translate](https://hl7.org/fhir/R5/conceptmap-operation-translate.html),
  [R4 Observation](https://hl7.org/fhir/R4/observation.html), [R5 Observation](https://hl7.org/fhir/R5/observation.html),
  [R4 DiagnosticReport](https://hl7.org/fhir/R4/diagnosticreport.html),
  [R5 DiagnosticReport](https://hl7.org/fhir/R5/diagnosticreport.html), [R4 validation](https://hl7.org/fhir/R4/validation.html)
- HL7 LIVD IG 1.0.0-ballot: [home](https://hl7.org/fhir/uv/livd/2024Jan/index.html),
  [mapping](https://hl7.org/fhir/uv/livd/2024Jan/general-mapping.html),
  [concepts](https://hl7.org/fhir/uv/livd/2024Jan/general-concepts.html),
  [definitions](https://hl7.org/fhir/uv/livd/2024Jan/general-definitions.html),
  [package manifest](https://hl7.org/fhir/uv/livd/2024Jan/package.manifest.json)
- RNDS: [REL objective](https://rnds-guia.saude.gov.br/docs/rel/objetivo-rel/),
  [information model](https://rnds-guia.saude.gov.br/docs/rel/mi-rel/),
  [computational model](https://rnds-guia.saude.gov.br/docs/rel/mc-rel/),
  [FHIR artifacts](https://rnds-fhir.saude.gov.br/artifacts.html),
  [BRDiagnosticoLaboratorioClinico 3.2.1](https://rnds-fhir.saude.gov.br/StructureDefinition-BRDiagnosticoLaboratorioClinico-3.2.1.html),
  [BRNomeExameLOINC](https://rnds-fhir.saude.gov.br/CodeSystem-BRNomeExameLOINC.html)
- Ministry of Health: [Portaria 2.073/2011](https://bvsms.saude.gov.br/bvs/saudelegis/gm/2011/prt2073_31_08_2011.html),
  [ACT nº 14/2024 work plan](https://www.gov.br/saude/pt-br/acesso-a-informacao/licitacoes-e-contratos/termos-de-cooperacao/2024/act-no-14-2024-seidigi/plano-de-trabalho),
  [REL v4 presentation, 2025](https://www.gov.br/saude/pt-br/centrais-de-conteudo/apresentacoes/2025/modelos-informacionais-do-rel-rac-e-teleinterconculta.pdf)
- US: [45 CFR 170.213](https://www.law.cornell.edu/cfr/text/45/170.213),
  [ONC HTI-1](https://healthit.gov/regulations/hti-rules/hti-1-final-rule/), [US Core](https://hl7.org/fhir/us/core/),
  [US Core USCDI](https://hl7.org/fhir/us/core/uscdi.html),
  [lab Observation](https://hl7.org/fhir/us/core/StructureDefinition-us-core-observation-lab.html),
  [lab DiagnosticReport](https://hl7.org/fhir/us/core/StructureDefinition-us-core-diagnosticreport-lab.html),
  [Specimen](https://hl7.org/fhir/us/core/StructureDefinition-us-core-specimen.html)
- Tools: [HAPI releases](https://github.com/hapifhir/hapi-fhir/releases),
  [HAPI versions](https://hapifhir.io/hapi-fhir/docs/getting_started/versions.html),
  [HAPI instance validator](https://hapifhir.io/hapi-fhir/docs/validation/instance_validator.html),
  [HAPI packages](https://hapifhir.io/hapi-fhir/docs/server_jpa/packages.html),
  [HAPI ConceptMap provider](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/provider/BaseJpaResourceProviderConceptMap.java),
  [jpaserver-starter](https://github.com/hapifhir/hapi-fhir-jpaserver-starter),
  [Firely SDK releases](https://github.com/FirelyTeam/firely-net-sdk/releases),
  [Hl7.Fhir.R4](https://www.nuget.org/packages/Hl7.Fhir.R4),
  [Firely.Fhir.Validation.R4](https://www.nuget.org/packages/Firely.Fhir.Validation.R4),
  [firely-validator-api](https://github.com/FirelyTeam/firely-validator-api),
  [Firely profile validation](https://docs.fire.ly/projects/Firely-NET-SDK/en/latest/validation/profile-validation.html),
  [HL7 validator releases](https://github.com/hapifhir/org.hl7.fhir.core/releases)

LOINC® is a registered trademark of Regenstrief Institute, Inc. HL7® and FHIR® are registered trademarks of Health
Level Seven International.

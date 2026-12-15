# LOINC® structure for mapping local lab tests

Issue: [#2](https://github.com/KauaVilasBoas/LOINCForge/issues/2) · Researched: 2026-12-14 · Feeds: #13, #14, #16, #17, #22

How LOINC is organized for lab mapping, where mappers go wrong, and what a unit check can prove. License questions are
answered in [`loinc-licensing.md`](loinc-licensing.md) and [ADR 006](../adr/006-loinc-out-of-git-ci-downloads-pinned-release.md);
this file does not repeat them. loinc.org refuses automated reading, so the LOINC structure below comes from open
copies of Regenstrief material (the LOINC FHIR code system definition, the Mapper's Guide hosted by the NLM) and from
HL7 and peer-reviewed sources. The loinc.org pages still to read are listed under [Not verified](#not-verified).

## Summary

- A LOINC term is defined by six axes: component, property, time aspect, system (specimen), scale and method. Two
  local tests that differ on any axis need different codes, and the property and system axes are where real mappings
  go wrong most often.
- For retrieval, the useful names are the long common name, the short name, the display name, the related names
  (synonyms per axis) and, for Portuguese, the pt-BR linguistic variant.
- Published audits find 4% to 9% of lab mappings wrong; in a 2022 PCORnet study, half of the wrong tests had the wrong
  property, and most wrong results had the wrong specimen.
- A UCUM unit check proves only that the unit fits the property's dimension. It catches mass against molar
  concentration; it cannot confirm the analyte, specimen or method, and it is blind to arbitrary units and
  annotations.

## 1. The six axes

Each LOINC term carries six major axes, and the fully specified name is the six values joined by colons
([LOINC code system definition, properties COMPONENT to METHOD_TYP](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-test-utilities/src/main/resources/loinc-ver/v269/loinc.xml);
[FHIR R4, Using LOINC, §4.3.3.7](https://hl7.org/fhir/R4/loinc.html)). The code system definition cited here is the
Regenstrief-authored FHIR `CodeSystem` template for LOINC 2.69, kept in the HAPI FHIR repository.

| Axis | Field | What it says | Lab examples |
|---|---|---|---|
| 1. Component | `COMPONENT` | the analyte, with optional sub-parts after `^`: challenge, adjustment, count | glucose; glucose after a 75 g oral load at 30 min; islet cell Ab.IgG |
| 2. Property | `PROPERTY` | the kind of quantity | mass concentration `MCnc` (mg/dL), substance concentration `SCnc` (mmol/L), arbitrary concentration `ACnc`, titer `Titr` |
| 3. Time aspect | `TIME_ASPCT` | a point in time or an interval | `Pt` (one sample); `24H` (24-hour urine) |
| 4. System | `SYSTEM` | specimen or system | `Ser`, `Plas`, `Ser/Plas`, `Bld` (whole blood), `Urine` |
| 5. Scale | `SCALE_TYP` | type of scale | `Qn` quantitative, `Ord` ordinal, `Nom` nominal, `Nar` narrative, `Doc`, `Multi` |
| 6. Method | `METHOD_TYP` | method, when it changes the meaning | blank (methodless); immunoassay; confirm versus screen |

Sources for the examples: [Lin et al., AMIA 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf)
(islet cell Ab.IgG mapped as `ACnc` while the results were titers; cocaine screen versus confirm; the 30-minute glucose
challenge), [Vreeman et al., JAMIA 2017, PMC6251552](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251552) (`MCnc` needs a
mass over a volume, mmol/L is molar, mg/24 h is a mass rate), [FHIR R4, §4.3.3.9.3](https://hl7.org/fhir/R4/loinc.html)
(scale types), [Mapper's Guide v1.6](https://lhncbc.nlm.nih.gov/assets/files/LOINC_1.6_Top2000CommonLabResultsUS3.pdf)
(`Ser/Plas`, `Bld` in its "System Adjusted" column), [Lin et al., AMIA 2011, PMC3243154](https://pmc.ncbi.nlm.nih.gov/articles/PMC3243154)
(g/24 h implies a 24-hour time aspect).

Two consequences for mapping, from the same sources:

- **Mass and molar are different codes.** LOINC has one code for an analyte reported in molar units and another for
  mass concentration; the Mapper's Guide ships an SI version of the Top 2000+ for countries that report in molar units
  ([Mapper's Guide v1.6](https://lhncbc.nlm.nih.gov/assets/files/LOINC_1.6_Top2000CommonLabResultsUS3.pdf), chemistry
  section).
- **Granularity is a choice.** A specific test (Ab.IgG, a method) can be wrongly mapped to a general one (Ab,
  methodless) and the other way round; the 2010 audit counts both as errors
  ([Lin 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf)).

## 2. Where the axes live in the release files

File paths are those a LOINC loader reads from the release zip
([HAPI LOINC upload properties](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/LoincUploadPropertiesEnum.java)):

| File | What it holds for mapping |
|---|---|
| `LoincTable/Loinc.csv` | one row per term: `LOINC_NUM`, the six axes, `CLASS`, `CLASSTYPE` (1 = laboratory), the name fields of section 3, `STATUS`, `STATUS_REASON`, `STATUS_TEXT`, `CHANGE_REASON_PUBLIC`, `EXAMPLE_UNITS`, `EXAMPLE_UCUM_UNITS`, `ORDER_OBS`, `COMMON_TEST_RANK`, `COMMON_ORDER_RANK`, `EXTERNAL_COPYRIGHT_NOTICE`, `VersionFirstReleased`, `VersionLastChanged` |
| `LoincTable/MapTo.csv` | replacement terms for deprecated or discouraged codes (`MAP_TO`) |
| `AccessoryFiles/PartFile/Part.csv`, `LoincPartLink_*.csv` | each axis value as a Part (`PartNumber` `LP…`, `PartTypeName`, `PartName`, `PartDisplayName`, `Status`) and the links from terms to their parts |
| `AccessoryFiles/LinguisticVariants/*` | translations: the six axes, short name, long common name and a display name per language |
| `AccessoryFiles/ComponentHierarchyBySystem/*`, `MultiAxialHierarchy/*` | hierarchies by component and system |
| `AccessoryFiles/Top2000Results/US/*`, `.../SI/*` | the Top 2000+ lab results, in US (mass) and SI (molar) versions |

Field meanings come from the code system definition
([loinc.xml](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-test-utilities/src/main/resources/loinc-ver/v269/loinc.xml)):

- `STATUS` is one of `ACTIVE`, `TRIAL`, `DISCOURAGED`, `DEPRECATED`; deprecated codes are inactive. `STATUS_REASON`
  classifies why (for example ambiguous or duplicate), and `MAP_TO` names the term to use instead of a deprecated or
  discouraged one. FHIR treats deprecated codes as inactive in value sets
  ([FHIR R4, §4.3.3.1](https://hl7.org/fhir/R4/loinc.html)).
- Part codes use the `LP` prefix with a check digit ([FHIR R4, §4.3.3.4](https://hl7.org/fhir/R4/loinc.html)). The
  component splits into analyte, challenge, adjustment and count sub-parts at each `^`
  ([loinc.xml](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-test-utilities/src/main/resources/loinc-ver/v269/loinc.xml)).
- `EXAMPLE_UNITS` mixes units that submitters sent; `EXAMPLE_UCUM_UNITS` gives UCUM examples. Neither is normative
  (same file; [PMC6251552](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251552)). About half of LOINC codes have at
  least one example UCUM unit ([LUMA, Applied Sciences 2022, §2.1](https://www.mdpi.com/2076-3417/12/12/5848)).
- `COMMON_TEST_RANK` ranks about 2000 common US lab tests; `ORDER_OBS` says whether a term is for orders,
  observations or both.

## 3. The name fields that matter for retrieval

From the code system definition ([loinc.xml](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-test-utilities/src/main/resources/loinc-ver/v269/loinc.xml)):

| Field | What it is | Use in retrieval |
|---|---|---|
| Fully specified name | the six axes joined by `:` (`Glucose:MCnc:Pt:Ser/Plas:Qn`) | axis-by-axis comparison and explanations |
| `LONG_COMMON_NAME` | readable full name, built by a table-driven algorithm with most abbreviations expanded | main text for lexical and embedding search |
| `SHORTNAME` | short name, algorithmic, with abbreviations and acronyms | close to how labs abbreviate; good for matching messy local names |
| `DisplayName` | clinician-friendly name built from per-part display text | more concise; a second text view |
| `RELATEDNAMES2` | synonyms for each of the six parts | query expansion and synonym-aware indexing |
| `CONSUMER_NAME` | experimental consumer-friendly name | low value for lab mapping |

FHIR displays use `LONG_COMMON_NAME` or `SHORTNAME` ([FHIR R4, §4.3.3.1](https://hl7.org/fhir/R4/loinc.html)). A
loader that builds a FHIR code system takes the long common name as display and keeps the short name as a designation
([HAPI concept import](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/ImportLoincStep2HandleConcepts.java)).

**pt-BR.** The Brazilian Portuguese variant (linguistic variant 11, translated by the HL7 Brazil Institute) ships in
the release ([`loinc-licensing.md`, answer 5](loinc-licensing.md)). A linguistic variant row carries the six axes,
the short name, the long common name and a display name in the target language
([HAPI linguistic variant import](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/ImportLoincStep20LinguisticVariant.java)).
Which of those fields the pt-BR file fills, and its coverage, are in the variant's own read-me, still unread.

## 4. Regenstrief's mapping guidance

- **The Top 2000+ and its Mapper's Guide.** The list covers about 98% of the test volume of three large US
  organizations that mapped all their lab tests; the ranks come from their statistics, and tests added later on expert
  opinion get rank 3000 ([PMC4795577, Figure 1](https://pmc.ncbi.nlm.nih.gov/articles/PMC4795577);
  [Mapper's Guide v1.6, June 2017](https://lhncbc.nlm.nih.gov/assets/files/LOINC_1.6_Top2000CommonLabResultsUS3.pdf),
  "Note about ranks"). The guide's general advice, in our words:
  1. ask instrument and kit manufacturers and reference labs for their LOINC codes first;
  2. search the common-test list first and work by lab section;
  3. build a master list of local tests with their units and sample values, which RELMA can extract from HL7 result
     messages, and use the units to keep only terms whose property fits;
  4. know that some instrument outputs (internal flags, accounting items) have no LOINC code.
  The guide then gives advice per test class (allergy, blood bank, chemistry...) with example UCUM units per term.
- **RELMA's workflow.** Import the local terms, search, narrow the candidates (for example by adding the specimen),
  sort by how many institutions mapped each candidate, read the candidate's details (names, units, qualitative or
  quantitative), compare the property, and assign. Community mapping columns show how many local codes and
  institutions chose a term; the repository started with 91,960 mappings from 18 organizations
  ([Dixon et al., Lab Med 2015, PMC4832593](https://pmc.ncbi.nlm.nih.gov/articles/PMC4832593), methods and case
  example). The community mappings themselves may not be copied or shared ([`loinc-licensing.md`](loinc-licensing.md),
  §7).
- **Validation rules.** Regenstrief checked 102,579 community mappings with automatic rules (unknown units, deprecated
  or discouraged code, units against property, units against scale, a concentration without a denominator); 95.3%
  passed every rule. The authors call the rules not absolute and did no manual review
  ([Vreeman et al., JAMIA 2015, PMC4795577](https://pmc.ncbi.nlm.nih.gov/articles/PMC4795577), Table 1, Table 3).

## 5. Common mapping errors, with published evidence

| Study | Data | Error rate | Where the errors are |
|---|---|---|---|
| [Lin et al., AMIA 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf) | 9,027 tests at ARUP, Intermountain and Regenstrief mapped to 3,669 codes; 884 reviewed by hand | 36 tests (4%) with an error on at least one axis; 4 mapped to an unrelated code | per axis, of 880 reviewed: component 14, property 10, system 8, method 7, time 0, scale 0; the system axis could not be judged for 562 tests because the local data did not say the specimen |
| [Lin et al., AMIA 2011, PMC3243154](https://pmc.ncbi.nlm.nih.gov/articles/PMC3243154) | same three institutions, 4,876 tests | 34 of 479 sampled tests removed as mapping errors (Table 7) | unit and value heterogeneity across sites |
| [Vreeman et al., JAMIA 2015, PMC4795577](https://pmc.ncbi.nlm.nih.gov/articles/PMC4795577) | 102,579 test-unit records from 35 institutions | 4.7% flagged by rules | property/units mismatch 2.3%, concentration without denominator 1.6%, unknown units 1.4%, discouraged 0.6%, deprecated 0.3%, scale/units 0.3% |
| [McDonald et al., JAMIA 2022, PMC9846663](https://pmc.ncbi.nlm.nih.gov/articles/PMC9846663) | PCORnet, 3,029 quantitative tests, 179,569,051 results | 8.7% of tests, 4.6% of results wrong; correction brought results to 99.9% right | of wrong tests: property 50.2%, analyte 22.4%, specimen 8.7%; of wrong results: specimen 52.9%, property 32.1%, HPF/LPF 13.2%; by class: urinalysis 17.9%, flow cytometry 14.9%, hematology 7.5%, chemistry 0.4% |
| [JAMIA 2022, PMC9277627](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627) | five medical centers, tests covered by manufacturers' LIVD files | 136 of 331 tests coded differently from the LIVD suggestion | 24-hour against random urine, quantitative against qualitative, methodless codes, mass against molar units |

Error types the authors name: human slips, mapping at the wrong granularity, not knowing what the test measures, and
not knowing how the test is used locally ([Lin 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf));
inconsistencies across sites come mostly from method, scale and property choices
([Lin et al., J Biomed Inform 2012, PMC3374914](https://pmc.ncbi.nlm.nih.gov/articles/PMC3374914)). Concrete
examples: plasma lactate in mmol/L mapped to a mass-concentration term
([PMC4795577](https://pmc.ncbi.nlm.nih.gov/articles/PMC4795577)); mg/dL results under a substance-concentration code
([PMC9846663](https://pmc.ncbi.nlm.nih.gov/articles/PMC9846663)); a titer mapped as arbitrary concentration
([Lin 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf)); calcium results in mmol/L stored under
a mg/dL code ([Hauser et al., JAMIA 2018, PMC6251580](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251580)).

## 6. UCUM units and the property axis

- LOINC does not fix the units of a term, but the reported unit must be dimensionally consistent with the property:
  `MCnc` takes a mass over a volume, `SCnc` a substance amount over a volume, `MRat` a mass per time
  ([PMC6251552](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251552); [LUMA §3](https://www.mdpi.com/2076-3417/12/12/5848)).
- UCUM gives a case-sensitive grammar, a dimension for every unit over seven base units, and conversion between units
  of the same dimension ([UCUM specification, §§3, 7, 17, 19–20](https://ucum.org/ucum)). A system that only compares
  unit strings misses equivalences, so a check must parse and canonicalize (same, §2).
- **What a unit check can prove:** the unit is commensurable with the property. That catches mass against molar
  concentration, rate against concentration, and a concentration without a denominator, which are among the most
  frequent errors in section 5.
- **What it cannot prove:**
  - the analyte, specimen or method are right: a dimensionally correct unit says nothing about them (our conclusion;
    Hauser et al. note that a correct LOINC assignment is a precondition for any unit conversion,
    [PMC6251580](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251580));
  - mass against molar equivalence of values: converting needs the molecular weight, which UCUM does not hold
    ([PMC6251552](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251552));
  - arbitrary units: `[IU]` and similar are not commensurable with any other unit, so only literal matches work
    ([UCUM §24](https://ucum.org/ucum));
  - counts and annotations: text in curly braces adds no meaning, so `10*3/uL{cells}` checks the same as `10*3/uL`
    ([UCUM §§6, 12](https://ucum.org/ucum));
  - dimensionless properties: `%`, ratios and 78 dimensionless properties give weak checks
    ([LUMA §3.2](https://www.mdpi.com/2076-3417/12/12/5848)).
- **Mapping properties to UCUM.** LUMA mapped 159 of LOINC 2.72's 176 quantitative properties to a UCUM base-unit form
  with confidence, as a FHIR `ConceptMap` ([LUMA](https://www.mdpi.com/2076-3417/12/12/5848), §3).

## Error taxonomy for the evals

One line per axis; each wrong top-1 is classified by comparing the predicted code's axes with the gold code's axes
(more than one line can apply):

| Error class | Rule | Example |
|---|---|---|
| `component` | analyte or its sub-parts differ (including challenge or adjustment) | fasting glucose against 2-hour post-load glucose |
| `property` | property differs | `MCnc` against `SCnc` (mg/dL against mmol/L); `ACnc` against `Titr` |
| `time` | time aspect differs | `Pt` against `24H` urine |
| `system` | system differs | `Ser/Plas` against `Bld`; `Urine` against `Ser` |
| `scale` | scale differs | `Qn` against `Ord` |
| `method` | method differs, including methodless against method-specific | blank against immunoassay; screen against confirm |
| `granularity` | same axes except one is more general (component sub-part or method left blank) | Ab.IgG against Ab |
| `status` | predicted code is deprecated or discouraged where the gold is its `MAP_TO` replacement | an old code instead of its replacement |
| `unrelated` | four or more axes differ | a different test entirely |
| `no-loinc` | a code was proposed where the gold says no LOINC applies (or the reverse) | an internal instrument flag mapped to a LOINC |

## Fields the loader must keep

For #13, beyond what `loinc-licensing.md` already asks (`EXTERNAL_COPYRIGHT_NOTICE`, status, version):

- **From `Loinc.csv`:** `LOINC_NUM`; `COMPONENT`, `PROPERTY`, `TIME_ASPCT`, `SYSTEM`, `SCALE_TYP`, `METHOD_TYP`;
  `CLASS`, `CLASSTYPE`; `LONG_COMMON_NAME`, `SHORTNAME`, `DisplayName`, `RELATEDNAMES2`; `STATUS`, `STATUS_REASON`;
  `EXAMPLE_UNITS`, `EXAMPLE_UCUM_UNITS`; `ORDER_OBS`; `COMMON_TEST_RANK`, `COMMON_ORDER_RANK`;
  `EXTERNAL_COPYRIGHT_NOTICE`; `VersionFirstReleased`, `VersionLastChanged`.
- **From `MapTo.csv`:** the replacement for each deprecated or discouraged code.
- **From the Part files:** part number, type, name and display name, and the term-to-part links, so the component's
  sub-parts and the axis synonyms can be indexed and explained.
- **From the pt-BR linguistic variant:** the translated axes, short name, long common name and display name.
- **From the Top 2000+ (US and SI):** the rank, as a prior for common tests.
- Unchanged field contents and every code with an official display name, per ADR 006.

## Implications for LOINCForge

1. **Explanations and errors speak in axes.** The review screen shows the six axes of each candidate next to the local
   test's specimen and unit; the evals report wrong top-1 by the taxonomy above.
2. **The two most frequent errors are cheap to catch.** Property errors (unit against property, via UCUM) and specimen
   errors (local specimen against the `SYSTEM` axis) are exactly the two checks #22's Specification already plans. A
   failed check sends the item to review; a passed check proves little beyond the dimension.
3. **Index more than one name.** Lexical and vector retrieval (#16) index `LONG_COMMON_NAME`, `SHORTNAME`,
   `DisplayName`, `RELATEDNAMES2` and the pt-BR names, not only the display.
4. **Status matters.** Candidates exclude deprecated codes by default and follow `MAP_TO`; discouraged codes are shown
   with a warning.
5. **Both unit conventions need a prior.** A lab may report an analyte in mass or in molar units, and each has its own
   code; the US (mass) and SI (molar) Top 2000+ ranks are both useful priors.
6. **The specimen is often missing from local names.** In the 2010 audit the specimen could not be judged for 562 of
   880 tests. The catalog import (#19) should treat the specimen column as important, and the matcher should say when
   it assumed the specimen.

### Follow-up issues proposed

For the orchestrator, with Kauã's approval:

- **Comment on #13** (loader): the field list above, `MapTo.csv`, the Part files and the pt-BR variant.
- **Comment on #17** (eval harness): report wrong top-1 by the taxonomy above (one count per error class).
- **Comment on #16** (retrieval baseline): index the five name fields and the pt-BR names; exclude deprecated codes and
  follow `MAP_TO`.
- **Comment on #14** (synthetic dataset): generate variants per axis (specimen dropped, mass against molar unit, short
  name abbreviations) so the evals exercise each error class.

## Not verified

- The LOINC Users' Guide sections on each axis, the property abbreviation table and the status definitions were not
  read on loinc.org; the definitions above come from Regenstrief's FHIR code system template for LOINC 2.69 (in the
  HAPI repository) and from the papers cited.
- Whether a newer Mapper's Guide than v1.6 (June 2017) exists.
- Which fields the pt-BR variant file fills and its coverage (its read-me is inside the download).
- The exact meaning of every `STATUS_REASON` value.
- loinc.org pages for Kauã to read in a browser:
  - <https://loinc.org/kb/users-guide/major-parts-of-a-loinc-term> (the six axes and the property table)
  - <https://loinc.org/kb/users-guide/examples-for-loinc-property-matching> (property and units)
  - <https://loinc.org/usage/obs/> (Top 2000+ and the current Mapper's Guide)
  - <https://loinc.org/relma/> (RELMA and its manual)
  - <https://loinc.org/translations/pt-br> (already read in #1; the variant's field list)

## Sources

- Regenstrief's LOINC FHIR code system template (LOINC 2.69), in the HAPI FHIR repository:
  [loinc.xml](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-test-utilities/src/main/resources/loinc-ver/v269/loinc.xml)
- HAPI FHIR LOINC import code: [upload properties](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/LoincUploadPropertiesEnum.java),
  [concepts](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/ImportLoincStep2HandleConcepts.java),
  [linguistic variants](https://github.com/hapifhir/hapi-fhir/blob/master/hapi-fhir-jpaserver-base/src/main/java/ca/uhn/fhir/jpa/batch2/jobs/term/loinc/ImportLoincStep20LinguisticVariant.java)
- [HL7 FHIR R4, Using LOINC with FHIR](https://hl7.org/fhir/R4/loinc.html)
- [LOINC Mapper's Guide to the Top 2000+ US lab tests, v1.6 (NLM copy)](https://lhncbc.nlm.nih.gov/assets/files/LOINC_1.6_Top2000CommonLabResultsUS3.pdf)
- Papers: [Lin 2010](https://lhncbc.nlm.nih.gov/LHC-publications/PDF/pub2010042.pdf),
  [PMC3243154](https://pmc.ncbi.nlm.nih.gov/articles/PMC3243154), [PMC3374914](https://pmc.ncbi.nlm.nih.gov/articles/PMC3374914),
  [PMC4795577](https://pmc.ncbi.nlm.nih.gov/articles/PMC4795577), [PMC4832593](https://pmc.ncbi.nlm.nih.gov/articles/PMC4832593),
  [PMC9846663](https://pmc.ncbi.nlm.nih.gov/articles/PMC9846663), [PMC9277627](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627),
  [PMC6251552](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251552), [PMC6251580](https://pmc.ncbi.nlm.nih.gov/articles/PMC6251580),
  [LUMA, Applied Sciences 2022](https://www.mdpi.com/2076-3417/12/12/5848)
- [UCUM specification](https://ucum.org/ucum)

LOINC® is a registered trademark of Regenstrief Institute, Inc. HL7® and FHIR® are registered trademarks of Health
Level Seven International.

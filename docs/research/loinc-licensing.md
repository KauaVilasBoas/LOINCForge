# LOINC license, notices and what a public repository may hold

Issue: #1. Researched on 2026-12-14 against the license page last updated on 2026-08-06 and LOINC 2.83
(released 2026-08-19).

This summarizes the terms in our own words and cites them by section (§). It is not legal advice, and the license text
is not reproduced here: read it at the source. Sections are numbered as on the license page.

## Sources

| Source | URL | Read |
|---|---|---|
| LOINC Copyright Notice and License (`loinc.org/license` redirects here) | <https://loinc.org/kb/license> | 2026-12-14, browser |
| LOINC Brand guidelines (the issue's `?p=7862` link now returns 404) | <https://loinc.org/brand> | 2026-12-14, browser |
| Download LOINC (the issue's "Getting LOINC" link `?p=7451` now returns 404) | <https://loinc.org/downloads> | 2026-12-14, browser |
| Download API and API authentication | <https://loinc.org/kb/api/download>, <https://loinc.org/kb/api/auth> | 2026-12-14, browser |
| International adoption and the pt-BR translation page | <https://loinc.org/international>, <https://loinc.org/translations/pt-br> | 2026-12-14, browser |
| Basics of LOINC FAQ | <https://loinc.org/kb/faq/basics> | 2026-12-14, browser |
| Using LOINC with FHIR, copyright section | <https://hl7.org/fhir/R4/loinc.html> | 2026-12-14, fetch |
| HL7 Terminology, LOINC code system | <https://terminology.hl7.org/6.3.0/CodeSystem-v3-loinc.html> | 2026-12-14, fetch |
| HL7 LIVD implementation guide, license analysis | <https://hl7.org/fhir/uv/livd/2024Jan/qa-hta.html> | 2026-12-14, fetch |
| FHIR community chat, "LOINC license agreement" (2020) | <https://chat-archive.fhir.org/stream/179252-IG-creation/topic/LOINC.20license.20agreement.html> | 2026-12-14, fetch |
| CDC, LIVD test code mapping | <https://www.cdc.gov/laboratory-systems/php/livd-test-codemapping/index.html> | 2026-12-14, fetch |

loinc.org refuses automated reads, so its pages were opened in a real browser, read-only and without signing in, with
Kauã's approval.

## The license in short

- **What it covers.** The license names three groups of "Licensed Materials"
  ([license, definitions](https://loinc.org/kb/license)):
  - Group 1: LOINC codes, the LOINC Table, LOINC Table Core and the Changes File.
  - Group 2: RELMA, its database and Community Mappings, and the FHIR terminology service.
  - Group 3: accessory files, among them the Linguistic Variants files, the Part file, the Answer file and the
    Universal Lab Order Codes value set.
- **The grant.** Use, copy and distribute, for commercial or non-commercial purposes, forever and without fees,
  subject to the numbered terms ([license, grant](https://loinc.org/kb/license)). Using LOINC within those terms needs
  no other approval from Regenstrief ([FAQ](https://loinc.org/kb/faq/basics)).
- **The terms that matter for this project:**
  - §1: LOINC may not be used to develop or promote a different standard for identifying observations.
  - §2: The fields of Group 1 files and the field contents of Group 3 files may not be changed. New fields may be
    added to attach information to existing records.
  - §3: Records may be deleted, so a subset is allowed. New local records must use codes that start with "X".
  - §7: RELMA Community Mappings may not be copied, distributed or shared.
  - §8: A LOINC code and its name may travel in electronic records and messages with results without any notice.
  - §9: Copies of the Licensed Materials may be distributed without limit. Each copy carries the full Copyright Notice
    and License and the version. On the internet, the license must be on the download page.
  - §10: Portions of Group 1 and Group 3 may be built into products and services. The license lists test
    compendiums, data dictionaries, terminology services, software and implementation guides. Four conditions apply:
    - the product carries a short LOINC notice;
    - third-party content is either used under its owner's terms or removed;
    - every extracted item stays with its LOINC identifier and an official display name;
    - the version and the term status are strongly encouraged.
  - §11: Any use not described elsewhere carries the §10 notice. Questions go to `loinc@loinc.org`.
  - §12: Translations are assigned to Regenstrief and fall under the same license. Apart from translation, the license
    grants no right to create derivative works.
  - §13: The names Regenstrief and LOINC Committee may not suggest an endorsement, and the license grants no right to
    use Regenstrief's trademarks.
- **Third-party content.** Some terms carry another owner's copyright in the `EXTERNAL_COPYRIGHT_NOTICE` field. When
  those terms go into a product, that notice is added to the LOINC notice. Some accessory files contain SNOMED CT,
  UCUM, RadLex or IEEE content, each under its own license
  ([license, third-party section](https://loinc.org/kb/license)).

## Answers

### 1. May LOINC codes and names be committed to a public MIT repository?

Yes, under conditions. Only the LOINC content stays under the LOINC license, not under MIT.

- **The whole table.** Allowed as a copy under §9, if the full Copyright Notice and License and the version go with it.
  The release is about 88 MB zipped ([downloads](https://loinc.org/downloads)), and committing it gains us nothing over
  a local download.
- **A subset.** Allowed:
  - §3 lets records be deleted;
  - §10 lets portions of the LOINC Table go into software and documents;
  - the conditions: no field changed (§2), the §10 notice present, rows with `EXTERNAL_COPYRIGHT_NOTICE` removed or
    kept with their own notice (§10), every row with its code and an official display name (§10).
- **Top 2000+.** The Top 2000+ lab observations are a subset like any other. The Universal Lab Order Codes value set
  is a Group 3 file, so its field contents may not be changed (§2).
- **MIT does not cover it.** MIT cannot relicense LOINC content, so the files that hold it must say so.
- **HL7 reads it the same way.** HL7's LOINC code system page points to the LOINC license for implementers' license
  obligations and to the `EXTERNAL_COPYRIGHT_NOTICE` field for third-party content
  ([HL7 Terminology](https://terminology.hl7.org/6.3.0/CodeSystem-v3-loinc.html)).

### 2. May synthetic variants of LOINC names, paired with their codes, be published as a machine-learning dataset?

Not settled. Our reading leans toward yes, but the license does not answer it directly, so we ask Regenstrief first.

- **In favor:**
  - §2 allows new fields attached to existing LOINC records, and a local-style name next to a LOINC code is such a
    field.
  - §10 names test compendiums and data dictionaries as allowed products. Labs already share local-name-to-LOINC
    maps under the LOINC terms. For example, [Labcorp](https://www.labcorp.com/test-menu/resources/labcorp-loinc-map)
    offers its map to clients on request, with the LOINC notice.
- **Against:**
  - §12 grants no right to create derivative works except translations.
  - Variants made by abbreviating, reordering or misspelling LOINC names could be read as derivative works of the
    LOINC Table's name fields.
- **Not an issue:** §1 does not apply, because a mapping dataset does not compete as an identification standard.
- **Unverified:** whether Regenstrief treats rule-made variants as derivative works. §11 sends such questions to
  `loinc@loinc.org`.
- **If publication is allowed, each row still follows §10:** the LOINC code, an official display name and the term
  status, the §10 notice in the dataset card, and no third-party rows.

### 3. Which notice is required, where, and does it change every year?

- **Which:**
  - a product that includes portions of LOINC carries the short notice of §10, reproduced word for word in the
    [README](../../README.md#licensing-and-trademarks);
  - a full copy of the Licensed Materials carries the whole license (§9);
  - nothing is needed when codes and names travel inside result messages (§8).
- **Where (§10):**
  - for something downloaded from the internet, the page it is downloaded from, which here means the README;
  - for an online service such as an API or a web app, its license or terms of use;
  - a dataset or subset also carries the notice in its own folder.
  - Terms with third-party content add their `EXTERNAL_COPYRIGHT_NOTICE`.
  - FHIR artifacts put the notice in the `copyright` element of every value set that uses LOINC codes
    ([FHIR R4, LOINC copyright](https://hl7.org/fhir/R4/loinc.html)).
- **Every year? No longer.**
  - In 2020 the required notice carried a year range ("© 1995-2020"), and LOINC told the FHIR community that the range
    was mandatory, so implementers changed it every year
    ([FHIR chat, 2020-08-13 and 2020-09-05](https://chat-archive.fhir.org/stream/179252-IG-creation/topic/LOINC.20license.20agreement.html);
    [LIVD IG license analysis, a draft that says it may still change](https://hl7.org/fhir/uv/livd/2024Jan/qa-hta.html)).
  - The §10 notice in the current license has no year ([license](https://loinc.org/kb/license)), so it stays fixed
    until the license changes.
  - What changes is the version: LOINC is released in February and August, and monthly from 2027
    ([downloads](https://loinc.org/downloads)). Stating it is strongly encouraged (§10).

### 4. Do the name "LOINCForge" or the README wording need permission under the trademark guidelines?

- **The README wording does not need permission. It must follow the guidelines:**
  - LOINC® with the ® in headings and on first use in body text;
  - the trademark and copyright text from the license, as a footnote at the end of each document;
  - no LOINC logo, which is reserved and kept from use with other companies' software
    ([brand guidelines](https://loinc.org/brand)).
- **The project name is not among the uses the guidelines describe.**
  - The guidelines count the LOINC name itself as a LOINC mark, and any use they do not describe needs Regenstrief's
    approval, requested with a visual mockup ([brand guidelines](https://loinc.org/brand)).
  - §13 grants no trademark rights ([license](https://loinc.org/kb/license)). LOINC® is a registered US trademark of
    Regenstrief ([license](https://loinc.org/kb/license), [brand guidelines](https://loinc.org/brand),
    [USPTO record via Justia](https://trademarks.justia.com/752/64/loinc-75264579.html)).
  - A product name that contains "LOINC" is not among those uses.
- **Decision:** the name "LOINCForge" is kept by the maintainer's decision, aware of the brand guidelines. No
  permission was requested. The README states that the project is independent and not endorsed by Regenstrief.

### 5. The pt-BR linguistic variant

- **What it is:** the Brazilian Portuguese variant (LOINC linguistic variant 11), translated by the HL7 Brazil
  Institute. It ships in the LOINC download as `AccessoryFiles/LinguisticVariants/ptBR11LinguisticVariant.csv`
  ([pt-BR page](https://loinc.org/translations/pt-br), [international](https://loinc.org/international)).
- **License:** the Linguistic Variants files are Group 3. Translations are assigned to Regenstrief and fall under the
  same license (§12). Their field contents may not be changed (§2).
- **Same answers as for English:**
  - a subset may be committed with the §10 notice;
  - a pt-BR name counts as an official display name for §10;
  - synthetic variants of pt-BR names raise the same derivative-work question as answer 2.
- **No separate HL7 Brazil license:** none was found on loinc.org.
- **Unverified:** the variant's own read-me file, which is inside the download.

### 6. LIVD files published by IVD manufacturers

- **Who publishes them:** CDC hosts the LIVD files for SARS-CoV-2, mpox, HIV and Lyme tests, prepared with FDA, IICC,
  Regenstrief and others. Some files link to the manufacturer's own site
  ([CDC LIVD](https://www.cdc.gov/laboratory-systems/php/livd-test-codemapping/index.html)).
- **Terms:** the CDC page gives no license or terms of use for the files, only a disclaimer.
- **The LOINC part:** the LOINC codes and names inside the files remain LOINC content. Copying them follows §10: the
  notice, and each code with its display name. The HL7 LIVD guide carries the LOINC notice, and its license analysis
  found no problem with LOINC. That analysis is a draft that says it may still change
  ([LIVD IG license analysis](https://hl7.org/fhir/uv/livd/2024Jan/qa-hta.html)).
- **Unverified:** the terms inside each file and on each manufacturer's site. Downloading the spreadsheets was outside
  this reading. Until those terms are read, LIVD files are treated as not redistributable: issue #15 keeps them in
  `evals/**/private/` with a download script.

### 7. How should CI get LOINC data for the evals?

Regenstrief offers a Download API "designed for automated processing"
([Download API](https://loinc.org/kb/api/download)):

- authentication is HTTP Basic with a LOINC username and password ([authentication](https://loinc.org/kb/api/auth));
- it returns each release's metadata with an MD5 hash, and the zip file itself;
- Regenstrief asks clients not to poll more than once a day.

That removes ADR 004's concern that the site blocks automated clients. Each option has these costs:

| Option | What it costs |
|---|---|
| (a) Commit a small subset of LOINC lab terms as the CI candidate pool | <ul><li>LOINC content sits in the repository under its own license, not MIT. The repository's license note has to say so.</li><li>If the subset counts as a copy of the LOINC Table (§3 and §9), the full Copyright Notice and License and the version go next to it. If it counts as a portion of a product (§10), the short notice is enough. The safe reading is to ship both.</li><li>An extraction script that keeps the fields unchanged (§2) and drops third-party rows (§10).</li><li>A refresh at every release: twice a year, and monthly from 2027 ([downloads](https://loinc.org/downloads)).</li></ul> |
| (b) Download the pinned release in CI through the Download API | <ul><li>A LOINC account's credentials stored as a GitHub Actions secret, and never printed.</li><li>Pull requests from forks get no secrets, so their eval jobs skip.</li><li>Because of the once-a-day limit, the zip is cached by version. CI downloads only on a cache miss, and the pinned version and SHA-256 in `terminology/manifest.json` decide which release to use.</li><li>Nothing is redistributed: the files exist only on the runner and in the repository's Actions cache.</li></ul> |
| (c) Fixtures only, evals run locally | <ul><li>No eval runs in CI on real LOINC data. The eval gate (#27) cannot run, so regressions show up only in local runs.</li></ul> |

**Recommendation: (b).**

- It gives CI the real release without putting LOINC content in git.
- Its costs are one secret and a cache step.
- (a) is the fallback if the secret or the daily limit becomes a problem.
- In every option, the synthetic dataset stays private until Regenstrief answers question 2.

## Still unverified

- Whether Regenstrief treats synthetic name variants paired with codes as derivative works under §12 (answer 2).
- The terms of each LIVD file and manufacturer (answer 6).
- The pt-BR read-me inside the download (answer 5).

## Implications for LOINCForge

- **Conclusions:**
  - ADR 004's blocker is resolved: the license allows a subset in git under §3, §9 and §10. Whether to commit one is
    now a project decision.
  - ADR 004 assumed CI cannot download LOINC automatically. The official Download API shows it can, so that
    assumption no longer holds.
  - Options (a) and (b) both change ADR 004, whose decision is that CI never uses LOINC files. Either one needs a new
    ADR that supersedes 004. Only (a) also changes the root invariant that keeps LOINC content out of git.
  - The README uses the §10 notice word for word and keeps LOINC® and the footnote. The notice no longer needs a
    yearly edit.
  - Every place that shows LOINC content keeps the code and an official display name together (§10): datasets, the
    review app, FHIR exports.
- **Proposed follow-up issues** (the orchestrator creates them with Kauã's approval):
  - The ADR that supersedes 004 goes in the #1 pull request, with the README decisions table. With option (a), the
    root `CLAUDE.md` invariant and `terminology/CLAUDE.md` change too.
  - With option (b): `ci(evals)`, which downloads the pinned release in CI through the Download API, cached by
    version, with the credentials in a GitHub Actions secret.
  - With option (a): `chore(terminology)`, a committed lab subset for the CI evals:
    - an extraction script that runs on a local release;
    - the notice and the license file in the subset folder;
    - excluded third-party rows, recorded version, unchanged fields.
  - `chore`: Kauã emails `loinc@loinc.org` about the synthetic dataset (answer 2).
    The issue stays `status: blocked` until Regenstrief replies, and its result goes into this file.
- **Criteria to add to existing issues:**
  - #13 (loader): load `EXTERNAL_COPYRIGHT_NOTICE` and the term status, and record the LOINC version.
  - #14 (synthetic dataset): each row keeps the code, an official display name and the status; the dataset card
    carries the §10 notice; the dataset stays under `private/` until Regenstrief answers.
  - #15 (LIVD eval set): read each file's terms before committing it.
  - #17 and #27 (evals in CI): use the data the new ADR allows.
  - #28 and #29 (FHIR export): put the LOINC notice, and any third-party notices, in `copyright`.
  - #24, and the public API when it ships: show the notice in the terms of use.

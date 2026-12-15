# Market, buyers and competitors for lab test mapping

Issue: #5. Researched on 2026-12-14.

Facts with sources come first. Our hypotheses are kept apart, in "Where LOINCForge could differ". Pricing stays out of
this file.

## Sources and how they were read

- **Government, standards and paper sources:** fetched automatically on 2026-12-14. Each one is linked where it is
  cited.
- **loinc.org:** it refuses automated reads, so its pages were opened in a browser, read-only and without signing in,
  on 2026-12-14. The three pages planned for this issue had moved or were gone:
  - the mapping time estimates (`loinc.org/documentation/resources/loinc-mapping-key-activities-and-time-duration-estimates`)
    returns 404;
  - the IMO profile (`loinc.org/?p=20397`) returns 404;
  - the adopter directory moved to [loinc.org/directory](https://loinc.org/directory), whose entries link to each
    organization's own site.

  [loinc.org/mapping](https://loinc.org/mapping) was read in their place.
- **Refused automated reads:** some pages refused the fetch: Wolters Kluwer, Futuro da Saúde, the ONC ISA page and
  two AHRQ HCUP reports. Claims that rest on them are marked unverified or left out.

## Buyers and purchase triggers

### Brazil

- **Every lab result must reach the RNDS.**
  - Portaria GM/MS nº 8.276, of 2025-09-29, created the lab result model REL in the national health data network
    (RNDS) ([Portaria 8.276/2025](https://bvsms.saude.gov.br/bvs/saudelegis/gm/2025/prt8276_01_10_2025.html)).
    - Art. 3 requires lab results from the whole country to follow the model and be sent regularly to the RNDS.
    - Art. 2, XIII asks for the result to be coded according to LOINC or the coding of the public lab system GAL.
    - The ordinance took effect on publication and sets no phase-in. Technical specifications come later.
    - It revoked the earlier, narrower model (Portaria SAES/MS nº 883/2022).
  - Portaria GM/MS nº 10.341, of 2026-03-12, added the RELC: lab results with a clinical report
    ([CONASS summary](https://www.conass.org.br/conass-informa-n-47-2026-publicada-a-portaria-gm-n-10-341-que-altera-a-portaria-de-consolidacao-no-1-17-para-instituir-o-modelo-de-informacao-para-registro-de-atendimento-via-telecon/)).
    - Results must also be sent regularly to the RNDS, under Decreto nº 12.560/2025.
    - The test code may be LOINC, Tabela SUS, CBHPM or TUSS.
- **Coverage is still partial.** The Ministry of Health and Abramed, the association of diagnostic medicine
  companies, have a cooperation agreement
  ([work plan, second cycle](https://www.gov.br/saude/pt-br/acesso-a-informacao/licitacoes-e-contratos/termos-de-cooperacao/2024/act-no-14-2024-seidigi/plano-de-trabalho-aditivo)):
  - The first cycle translated the LOINC codes for seven notifiable diseases: dengue, Zika, chikungunya, yellow fever,
    Oropouche, Mayaro and West Nile fever. It also revised the REL.
  - The plan states that coverage is still partial. The other tests on the national notification list are not
    covered, and public and private labs have not fully adopted the revised REL.
  - The second cycle widens the LOINC translation and validation, starting with the diseases that matter most to
    surveillance.
- **Each lab needs its own connector.** Sending to the RNDS uses FHIR, and each lab builds the software that connects
  it ([UFG course material](https://repositorio.bc.ufg.br//bitstreams/4ca0c466-571d-40da-8041-e6bd03edd515/download)).
- **Who buys, as the sources show it:**
  - public and private clinical labs, which must send results;
  - the LIS vendors and integrators that build their connectors;
  - the Ministry and Abramed, which translate the LOINC codes for priority tests.
- **Unverified:**
  - Hospital and insurer requirements for LOINC. No public source was found, and for insurer billing the RELC
    accepts TUSS and CBHPM codes as well.
  - Which Brazilian LIS vendors already map to LOINC for the RNDS. No public source was found.

### United States

- **Electronic lab reporting to public health.**
  - Health IT certified to the ONC criterion §170.315(f)(3) creates HL7 v2.5.1 lab reports and, at a minimum,
    represents them with LOINC and SNOMED CT
    ([ONC test method](https://www.healthit.gov/test-method/transmission-public-health-agencies-reportable-laboratory-tests-and-valueresults)).
  - Hospitals report it under the CMS Promoting Interoperability program's electronic reportable lab result measure
    ([CMS measure specification](https://www.cms.gov/files/document/electronic-reportable-laboratory-result-reporting-2021-01-29.pdf)).
- **Coding gaps persist.**
  - In 7 million lab reports sent to health departments in two states, fewer than 20% carried a LOINC code for the
    test or a SNOMED CT code for the result
    ([Dixon et al., Lab Med 2015](https://pmc.ncbi.nlm.nih.gov/articles/PMC4832593)).
  - In a pilot at five medical centers from 2019 to 2021, the LOINC codes used by the centers differed from the
    manufacturers' LIVD codes for 136 of 331 tests, 41%
    ([Cholan et al., JAMIA 2022](https://pmc.ncbi.nlm.nih.gov/articles/PMC9277627);
    [SHIELD final report, 2023](https://aspe.hhs.gov/sites/default/files/documents/dd2b70e4088b215d0b1bbba21541de56/pcortf-final-report-shield.pdf)).
- **SHIELD.** The FDA-led effort has worked since 2015 with 70+ organizations toward uniform coding of in vitro
  diagnostic results. It became a collaborative community in 2023
  ([FDA SHIELD](https://www.fda.gov/medical-devices/diagnostic-data-program/systemic-harmonization-and-interoperability-enhancement-laboratory-data-shield)).
- **Health information exchanges.**
  - The Indiana Health Information Exchange is listed among LOINC users ([LOINC directory](https://loinc.org/directory)).
  - CyncHealth, an HIE, is named as a customer of IMO's normalization product
    ([IMO Precision Normalize](https://www.imohealth.com/imo-precision-normalize/)).
- **Unverified:** USCDI's laboratory requirements. The ONC ISA page refused automated reads, so the README's USCDI
  claim was not re-read in this research.

## Existing tools and services

| Offering | What it does | How it is sold (public information only) |
|---|---|---|
| RELMA (Regenstrief) | Free Windows mapping application, updated with each LOINC release but otherwise in maintenance mode ([LOINC mapping](https://loinc.org/mapping)). Its Community Mappings show how other organizations mapped a code. They may not be copied or redistributed ([license §7](https://loinc.org/kb/license)). | Free, with a LOINC account. |
| IMO Precision Normalize (IMO Health) | Maps clinical and lab data to standard codes, with LOINC as the default for lab, using NLP. It has a review interface to accept or adjust mappings, and claims up to 300,000 terms a minute ([IMO](https://www.imohealth.com/imo-precision-normalize/)). Cedars-Sinai used IMO for LOINC mapping ([IMO, 2025-10-29](https://www.imohealth.com/resources/inside-cedars-sinais-push-for-smarter-loinc-mapping/)). | SaaS or API, hosted by IMO or self-hosted. No public price. |
| Symedical and ALIGN (Clinical Architecture) | Symedical acquires and maintains terminologies, LOINC among them, and remaps when they change ([content acquisition](https://clinicalarchitecture.com/solutions/content-acquisition/)). ALIGN groups lab results on top of LOINC, serves as a mapping target for local lab terms, and claims to cover about 99% of lab results ([ALIGN](https://clinicalarchitecture.com/products/symedical/align)). | Through sales contact. No public price. |
| Healthcare Data Dictionary (Solventum, formerly 3M) | A terminology server whose content includes LOINC, with local lab codes mapped to LOINC concepts ([3M HDD fact sheet](https://multimedia.3m.com/mws/media/175976O/3m-hdd-overview-fact-sheet.pdf), [Inside Angle](https://insideangle.3m.com/his/?p=11781)). | Software plus consulting. No public price. |
| Health Language (Wolters Kluwer) | Lab mapping to LOINC with automated algorithms and manual review. Search results also describe LLM work. Unverified: the pages refused automated reads, so only search snippets were seen ([lab mapping article](https://www.wolterskluwer.com/en/expert-insights/lab-mapping-what-the-loinc)). | Unverified. |
| LIS, EHR and reference labs | Epic, Oracle Health, Dedalus, Mayo Clinic Laboratories, Quest and ARUP are listed among LOINC users. The directory has a "Mapping Service" category. Listing implies no endorsement ([LOINC directory](https://loinc.org/directory)). Whether their products map local catalogs to LOINC was not verified. | Not researched. |

Regenstrief itself notes that several commercial products help organizations map ([LOINC mapping](https://loinc.org/mapping)).
None of the vendor pages read here publishes an accuracy figure.

## Size signals

- **Brazil, labs.** About 27,000 clinical analysis labs, 85% of them micro or small companies
  ([Agência Sebrae, 2026-06-13](https://agenciasebrae.com.br/?p=40558)). The article cites no source for the number.
  An official count from CNES was not retrieved.
- **Brazil, volume.** 2.53 billion lab tests in 2024: 1.342 billion through SUS and 1.192 billion through private
  insurance. These figures come from Abramed's 7th Painel, as reported in the press
  ([Viva, 2025-08-07](https://viva.com.br/saude-e-bem-estar/brasil-realizou-mais-de-25-bilhoes-de-exames-laboratoriais-em-2024-alta-de-9.html)).
  The Painel itself was not read.
- **United States, labs.** 296,849 labs registered under CLIA in December 2026, 281,312 of them non-exempt
  ([CMS laboratory statistics](https://www.cms.gov/files/document/laboratory-statistics.pdf)). By certificate type:
  - 229,931 with a certificate of waiver;
  - 20,861 for provider-performed microscopy;
  - 15,364 accredited;
  - 15,156 with a certificate of compliance.
- **Catalog sizes.**
  - Local lab codes in 2007: 4,321 at ARUP, 1,667 at Intermountain and 7,387 at Regenstrief
    ([Lin et al. 2011](https://pmc.ncbi.nlm.nih.gov/articles/PMC3034110)).
  - 2,148 interface terms in two labs of a German university hospital
    ([Zunner et al., JAMIA 2013](https://academic.oup.com/jamia/article/20/2/293/897466)).
  - A 703-test file at an Indian Health Service facility ([Map to LOINC, 2003](https://pmc.ncbi.nlm.nih.gov/articles/PMC1479929)).
- **Volume is concentrated.** Regenstrief ranks the 20,000 most used LOINC codes, and the top 2,000 account for about
  99% of test volume ([LOINC mapping](https://loinc.org/mapping)).
- **Mapping effort.**
  - With RELMA, one German site mapped 1,660 of 2,148 terms, about 60 terms an hour or 500 a day
    ([Zunner et al.](https://academic.oup.com/jamia/article/20/2/293/897466)).
  - In a CDC and Indian Health Service pilot at five facilities, a purpose-built tool mapped 63% to 76% of active local
    tests, and 11% to 27% had to be mapped by hand
    ([Map to LOINC, 2003](https://pmc.ncbi.nlm.nih.gov/articles/PMC1479929)).
  - Institutions that had mapped on their own reached 59% to 88% of test volume before expert review
    ([Lin et al. 2011](https://pmc.ncbi.nlm.nih.gov/articles/PMC3034110)).
  - Regenstrief's own time estimates were not read, because the page now returns 404.

## Where LOINCForge could differ (hypotheses to test)

These are hypotheses, not findings. Each says how it would be tested.

1. **Portuguese first.**
   - The hypothesis: Brazilian labs need mapping that reads Portuguese local names. None of the tools above documents
     Portuguese support on the pages read.
   - The test: the eval set's pt-BR slice, and conversations with Brazilian labs and LIS vendors.
2. **Fit to the REL.**
   - The hypothesis: REL compliance is a nationwide obligation whose coverage is partial, so labs and LIS vendors need
     mapping plus FHIR output.
   - The test: whether REL submissions are actually enforced, and whether LIS vendors already cover it.
3. **Published, reproducible accuracy.**
   - The hypothesis: no vendor publishes accuracy on a documented dataset, so a reproducible number earns trust.
   - The test: whether buyers ask for it, and how our numbers compare with published studies.
4. **API first, embeddable in a LIS.**
   - The hypothesis: RELMA is a desktop application in maintenance mode, and LIS vendors would rather call an API than
     staff a terminology team.
   - The test: interest from one LIS vendor.
5. **Explicit policy plus review** (ADR 005).
   - IMO also offers review, so review alone is not a difference.
   - The hypothesis: what differs is an auto-accept policy whose precision is measured.
   - The test: the coverage at 95% precision metric.
6. **LIVD as a prior, not as the truth.**
   - Manufacturers' and labs' LOINC codes disagreed for 41% of tests in the SHIELD pilot.
   - The hypothesis: LIVD helps rank candidates but needs review.
   - The test: the LIVD eval set (#15).

## Still unverified

- Hospital and insurer requirements for LOINC in Brazil, and which Brazilian LIS vendors already map to LOINC.
- USCDI laboratory requirements (the ONC ISA page refused automated reads).
- Wolters Kluwer Health Language's offering (its pages refused automated reads).
- An official count of clinical labs in Brazil from CNES, and the Painel Abramed figures from the source itself.
- Regenstrief's mapping time estimates, whose page now returns 404.

## Implications for LOINCForge

- **The README "What is this?" section was checked against this file and corrected in the same pull request:**
  - the 11%–27% figure is from the CDC and Indian Health Service pilot, with its own tool, not from RELMA;
  - the 7 million reports figure comes from Dixon et al. 2015;
  - the Brazilian obligation is now in force (Portaria 8.276/2025), not upcoming;
  - "insurers" was dropped from the list of those who need LOINC, because no source was found.
- **The Brazilian case is the strongest public signal:** a nationwide obligation, with LOINC coverage the Ministry
  itself calls partial.
- **Follow-up issue:** [#48](https://github.com/KauaVilasBoas/LOINCForge/issues/48), "research: Brazilian LIS vendors
  and REL readiness". Which vendors send REL today, which code systems they use, and whether they map local catalogs
  to LOINC. Public sources were not enough, so it needs interviews or vendor documentation.
- **Criteria added to existing issues, as comments:**
  - [#32](https://github.com/KauaVilasBoas/LOINCForge/issues/32#issuecomment-7719304162) (LIVD import): treat LIVD
    codes as a prior that a person or the policy still confirms, because of the 41% mismatch in the SHIELD pilot.
  - [#15](https://github.com/KauaVilasBoas/LOINCForge/issues/15#issuecomment-7719304829) (LIVD eval set): state in the
    dataset card that LIVD reflects manufacturers' coding, which can differ from labs' coding.

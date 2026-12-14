# Prior art in automated LOINC® mapping and how to evaluate it

Issue: [#6](https://github.com/KauaVilasBoas/LOINCForge/issues/6) · Researched: 2026-12-14 · Feeds: #14, #15, #16, #17, #25, #27

The README's headline numbers are top-1 and top-5 accuracy before and after fine-tuning. This file reads the
published work on mapping local lab tests to LOINC (data, metric, baseline, result, and what stops comparison) and
ends with the evaluation protocol the phase 1 eval issues should follow. Licensing of the data is settled in
[`loinc-licensing.md`](loinc-licensing.md) and ADR 006; the LOINC structure and error taxonomy are in
[`loinc-for-mapping.md`](loinc-for-mapping.md) (#2).

Note on the issue's links: [PMC7646911](https://pmc.ncbi.nlm.nih.gov/articles/PMC7646911) is the VA study with
noisy labels across 130 sites (it uses random forests), and [PMC8861721](https://pmc.ncbi.nlm.nih.gov/articles/PMC8861721)
is a Flatiron Health oncology study (its best model is also a random forest). The issue's descriptions of the two
were swapped; this file uses the papers as published.

## Summary

- Published accuracies run from about 25% to 95%, but no two studies share a label space, a candidate set, a split or
  a metric. A classifier over 482 labels reports about 94%; embedding retrieval reports about 25% to 66% top-1; an LLM
  agent over a 1,487-code subset reports 81% to 90%.
- Two lessons repeat: lexical baselines (TF-IDF, BM25) are strong and beat off-the-shelf sentence embeddings, and
  contrastive fine-tuning with hard negatives is what lifts embeddings above them.
- No study splits by LOINC code with near-duplicate control, and only one reports coverage at a fixed accuracy. Both
  are what LOINCForge needs to claim a real gain.

## 1. The papers

### Parr et al., JAMIA 2018 — VA, noisy labels ([PMC7646911](https://pmc.ncbi.nlm.nih.gov/articles/PMC7646911))

- **Data:** VA Corporate Data Warehouse, 130 sites, 2000–2016, top 150 numeric tests per site; 140,565 instances
  regrouped into 94,845 labelled instances over 1,164 "LOINC keys" (codes grouped by interoperability level), plus
  42,720 unlabelled or rare ones (Methods, Results).
- **Inputs:** test name, specimen, units, and statistics of the numeric results (percentiles, mean, extremes), plus
  string-similarity features against LOINC names (Table 1).
- **Task:** classification over the 1,164 keys; a key never seen in training cannot be predicted.
- **Methods and results (Table 2, 5-fold cross-validation by site):** accuracy 0.568 to 0.607 for regularized logistic
  regression, 0.638 for a multiclass random forest, 0.649 for one-versus-rest random forests.
- **Labels:** the sites' own LOINC codes, noisy by design. On a manual check of 2 instances per site, accuracy weighted
  by test frequency was 95.9% on labelled and 84.7% on unlabelled data; where the model disagreed with the site's
  label, the model was right 83.2% of the time (Tables 3 and 4).
- **Hard to compare:** grouped label space, frequency-weighted accuracy, numeric tests only.

### Kelly et al., AMIA 2021 — Flatiron Health oncology ([PMC8861721](https://pmc.ncbi.nlm.nih.gov/articles/PMC8861721))

- **Data:** about 280 US cancer clinics; 450,000 sampled unique term, unit and panel rows over 482 labels (including
  "excluded"), against a LOINC catalog of about 95,000 codes (Datasets, Methods).
- **Inputs:** term, unit and panel, encoded as string-similarity vectors against LOINC or as token frequencies.
- **Task:** classification over the 482 labels.
- **Baselines (Table 2):** best target string match 16.0%; best source string match 48.4% (52.0% with unit and panel).
- **Results (Tables 3–5):** with string-similarity encoding, 93.1% (logistic regression), 94.0% (random forest) and
  93.0% (k-nearest neighbours); with token encoding, 87.3%, 94.5% and 88.95%. The best ensemble covered 80.5% of rows
  at 99.0% accuracy.
- **Split:** random 80/20 over rows, so near-duplicate terms sit on both sides; the labels come from clinical
  terminologists with no measured accuracy (Discussion).
- **Hard to compare:** small label space, random split, private oncology data.

### Tu et al., ML4H 2022 — contrastive fine-tuning of Sentence-T5 ([PMLR 193:343-355](https://proceedings.mlr.press/v193/tu22a.html))

- **Data:** MIMIC-III lab items, 579 source codes mapped to 571 LOINC targets; a first training stage uses only LOINC
  names (78,209 targets) with augmentation from `RELATEDNAMES2` synonyms and character and word noise; the second
  stage uses the MIMIC source-target pairs (sections 3.1–3.5, Figure 2).
- **Method:** Sentence-T5 encoder, triplet loss with online hard or semi-hard negative mining in large batches.
- **Baselines (Table 1, top-1/top-3/top-5):** TF-IDF 58.38/69.43/77.03; universal sentence encoder 25.04/33.51/40.93;
  BERT 36.78/48.70/55.44; STSB-RoBERTa 57.69/71.68/76.68; ST5-base off the shelf 60.00/81.00/85.66. SapBERT without
  fine-tuning reached 65.98/79.10/83.25 (Discussion).
- **Results:** first stage alone lifted top-1 from 54.06% to 68.05% with semi-hard mining (Table 2). Both stages, on
  an augmented test set, 5-fold cross-validation: 65.53 ± 1.85% top-1 and 86.52 ± 1.35% top-5 with 571 targets;
  56.95 ± 1.49% and 79.98 ± 1.75% when the candidate set grows to 2,313 targets by adding the 2,000 most frequent
  LOINC codes. Without the first stage, top-1 drops by about 6 points in both cases (Tables 3 and 4).
- **Split:** cross-validation over source pairs; the larger candidate set adds targets never seen in the second stage.
- **Takeaways:** training on LOINC's own names helps; bigger candidate sets cost about 9 points of top-1; TF-IDF beats
  plain BERT embeddings.

### Gronsbell et al., arXiv 2025 — PEHRT harmonization pipeline ([arXiv 2509.08553v3](https://arxiv.org/abs/2509.08553v3))

- **Scope:** a general EHR harmonization pipeline; LOINC mapping is one evaluation: VA local lab codes against 11,808
  curated mappings from OMOP, reported as top-k accuracy (section 5.3).
- **Results (Table 4, top-1/top-5/top-10, %):** OpenAI text-embedding-3-small 49.34/79.92/85.00; SBERT, which the
  table caption expands to SapBERT, 44.26/66.05/72.45; BGE 34.98/52.96/59.36; CODER 30.83/58.38/69.27; the
  pipeline's own BONMI+ 23.55/50.66/62.53; BioBERT and PubMedBERT below 8% top-1.
- **Hard to compare:** embeddings used without task fine-tuning; candidate set size and split not stated.

### Wu et al., JMIR 2026 — LabBridge, an LLM agent ([PMC13494520](https://pmc.ncbi.nlm.nih.gov/articles/PMC13494520/))

- **Data:** two emergency-department datasets: GDPH (Chinese, 317 frequent test names) and MIMIC-IV-ED (English, 288);
  candidates from the LOINC Universal Lab Order Codes value set refined to 1,487 codes (Methods).
- **Labels:** two annotators; raw agreement 63.4%, with most disagreements about specimen (serum, plasma, whole
  blood); a senior physician adjudicated (Methods).
- **Method:** translation to English, vector retrieval (text-embedding-ada-002) plus web background notes, few-shot
  LLM reasoning with a 5-vote majority and a validation loop; no fine-tuning (Methods).
- **Results (Table 1, all items, GDPH/MIMIC):** fuzzy string matching 0.28/0.28; BGE-M3 0.24/0.67; ada-002
  0.32/0.77; RAG with Qwen-2.5-7B 0.42/0.77; LabBridge with Qwen-2.5-7B 0.83/0.81. Across five LLMs, LabBridge reached
  81% to 90% (Abstract).
- **Hard to compare:** a 1,487-code candidate set (full-ontology runs score much lower, per the article's later
  sections, read through a summary); frequent tests only; prompts tuned on pilot data; the authors cannot exclude
  that the LLMs saw MIMIC mappings in pretraining.

### Related methods worth borrowing

- **SapBERT** ([Liu et al., NAACL 2021, arXiv 2010.11784](https://arxiv.org/abs/2010.11784)): trains on synonym pairs
  that share a UMLS concept, with in-batch hard-pair mining and a multi-similarity loss; reports Acc@1 and Acc@5 by
  nearest-neighbour search. Hard mining moved COMETA zero-shot Acc@1 from 52.3 to 67.2 (Table 2).
- **Bi-encoder plus cross-encoder** for LOINC Document Ontology titles: BM25 0.73, best re-ranked ensemble 0.90, with
  10-fold cross-validation over 800 titles ([Zuo et al., AMIA 2023, PMC10785935](https://pmc.ncbi.nlm.nih.gov/articles/PMC10785935)).
- **Hybrid lexical plus embedding** for lab unit harmonization: mean reciprocal rank 0.7985 for BM25, 0.5277 for
  embeddings alone, 0.8833 for the weighted hybrid, 0.9833 with a cross-encoder re-ranker
  ([de la Torre, arXiv 2505.00810](https://arxiv.org/abs/2505.00810), abstract).
- **Result-value distributions** as a language-independent signal: precision 0.33 for all mappings, 0.79 after a
  confidence cutoff, against 0.43 for RELMA, on 113 local codes ([BGLM, JAMIA Open 2022, PMC9696745](https://pmc.ncbi.nlm.nih.gov/articles/PMC9696745/)).

## 2. Why the numbers do not compare

| Factor | Range across the papers |
|---|---|
| Label space | 482 labels; 571 targets; 1,164 grouped keys; 1,487 codes; 2,313 targets; full LOINC |
| Task | classification over seen labels against retrieval over a candidate pool |
| Inputs | name only; name with unit, specimen and panel; result-value statistics |
| Split | random rows; by site; cross-validation over pairs; none |
| Gold labels | site codes (noisy); terminologists; two annotators at 63.4% agreement; OMOP curated maps |
| Metric | accuracy, frequency-weighted accuracy, top-k, MRR, precision after a cutoff |
| Test items | frequent tests only, numeric tests only, or all |

Sources: section 1. Our reading: a number is only meaningful with its candidate pool size, its split and its test
set, so the README must print those next to every result.

## 3. Evaluation protocol for LOINCForge

Each item below can become, or sharpen, a phase 1 issue.

1. **Candidate pool.** All active and trial lab terms of the pinned LOINC release (`CLASSTYPE` = laboratory, excluding
   deprecated), from the CI download of ADR 006. Also report results with the pool cut to the Top 2000+, so readers
   can compare with the smaller-pool studies.
2. **Splits by LOINC code, with siblings kept together.** No LOINC code in two of train, validation and test
   (already an `evals/` rule). Stricter: keep all codes that share a component in the same split, so mass and molar
   or serum and urine siblings cannot leak the answer. Report both splits.
3. **Two test conditions.** Unseen-code test (codes held out from fine-tuning, still in the candidate pool) and a
   seen-code, unseen-name test. Tu et al. show the pool size alone moves top-1 by about 9 points.
4. **No leakage from the synthetic generator.** Test names come from generator rules or seeds not used for training;
   normalized names are de-duplicated across splits; validation alone tunes hyperparameters; the test set is frozen by
   hash in its dataset card.
5. **A held-out realistic set.** Vendor names from LIVD files (#15), never used for training or tuning, plus a small
   pt-BR set of real lab catalog names labelled by two people with adjudication and reported agreement. Record
   acceptable alternative codes where reviewers disagree (for example serum against serum or plasma).
6. **Metrics.** Top-1, top-3 and top-5 (top-3 for comparison with Tu et al.), mean reciprocal rank, coverage at 95%
   precision, calibration error, errors per axis with the taxonomy of #2, and breakdowns by language, LOINC class and
   test frequency. Accuracy unweighted per test; frequency-weighted only when real volumes exist.
7. **Baselines on the same splits.** Exact and fuzzy string match; BM25 or TF-IDF; off-the-shelf embeddings
   (SapBERT, a multilingual model for pt-BR); a hybrid of lexical and vector retrieval with rank fusion; then the
   fine-tuned model, and later a re-ranker and the optional LLM strategy.
8. **Fine-tuning ablations.** Report the gain of training on LOINC names alone (Tu's first stage, with
   `RELATEDNAMES2` and pt-BR names) apart from training on pairs, and hard against semi-hard negatives.
9. **Statistics.** Five seeds with mean and standard deviation; paired bootstrap confidence intervals and McNemar's
   test between strategies on the same items.
10. **LLM caveat.** An LLM strategy is scored on the private pt-BR set first, because public sets (MIMIC, LIVD) may be
    in its pretraining data.

## Implications for LOINCForge

1. **The headline claim needs a strict test.** "Before and after fine-tuning" is credible only on the unseen-code,
   sibling-grouped split, with the lexical baseline on the same split; otherwise a gain can be memorization.
2. **Start from a strong lexical baseline.** TF-IDF or BM25 beat plain embeddings in two studies; #16's hybrid
   retrieval should be measured against BM25 alone, not only against off-the-shelf vectors.
3. **Train on LOINC's own text first.** Tu et al. gained about 6 points of top-1 from a LOINC-names-only stage; #25
   should include it, with siblings across axes as hard negatives.
4. **Coverage at precision is the product metric.** Only one study reports anything like it (80.5% of rows at 99.0%
   accuracy); the auto-accept policy of ADR 005 needs it.
5. **Annotation is hard even for people.** Two annotators agreed 63.4% of the time, mostly on specimen. The realistic
   set needs double labelling and alternative codes.
6. **Print the context next to every number.** Candidate pool size, split, dataset version and LOINC version go into
   each report and next to each README figure.

### Follow-up issues proposed

For the orchestrator, with Kauã's approval:

- **Comment on #14** (synthetic dataset): component-grouped split in addition to the code split; separate generator
  rules or seeds for test; cross-split de-duplication of normalized names; frozen test hash.
- **Comment on #15** (LIVD set): never used for training or tuning; record acceptable alternative codes.
- **Comment on #16** (retrieval baseline): BM25 alone, off-the-shelf SapBERT and a multilingual model, and the hybrid,
  all on the same splits; two pools (full lab subset and Top 2000+).
- **Comment on #17** (harness): top-3, MRR, per-class, per-language and per-frequency breakdowns, five seeds,
  bootstrap intervals and McNemar's test; candidate pool size and split in every report.
- **Comment on #25** (fine-tuning): a LOINC-names-only first stage and the stage and negative-mining ablations.
- **New, phase 1** `feat(evals): small pt-BR realistic eval set with double annotation`: real public lab catalog
  names, two annotators, adjudication, agreement reported, alternative codes recorded; kept under `private/` until the
  licensing of each source is checked. Depends on #2 and #17.

## Not verified

- Tu et al.'s exact split for the larger candidate set (which added codes were seen in the first stage) beyond what
  sections 3.5 and 4 state.
- LabBridge's per-model rows for Llama and the full-ontology results come from the end of a long article read through
  a summary, not line by line; the headline 81% to 90% is from the abstract.
- The JMIR PDF of LabBridge refused automated download; the PMC version was used.
- No loinc.org page was needed for this topic.

## Sources

- [Parr et al., JAMIA 2018, PMC7646911](https://pmc.ncbi.nlm.nih.gov/articles/PMC7646911)
- [Kelly et al., AMIA 2021, PMC8861721](https://pmc.ncbi.nlm.nih.gov/articles/PMC8861721)
- [Tu et al., ML4H 2022, PMLR 193](https://proceedings.mlr.press/v193/tu22a.html)
- [Gronsbell et al., arXiv 2509.08553v3 (3 Dec 2025)](https://arxiv.org/abs/2509.08553v3)
- [Wu et al., JMIR 2026, PMC13494520](https://pmc.ncbi.nlm.nih.gov/articles/PMC13494520/) (also
  [JMIR e92499](https://www.jmir.org/2026/1/e92499))
- [Liu et al., SapBERT, arXiv 2010.11784](https://arxiv.org/abs/2010.11784)
- [Zuo et al., AMIA 2023, PMC10785935](https://pmc.ncbi.nlm.nih.gov/articles/PMC10785935)
- [de la Torre, arXiv 2505.00810](https://arxiv.org/abs/2505.00810)
- [BGLM, JAMIA Open 2022, PMC9696745](https://pmc.ncbi.nlm.nih.gov/articles/PMC9696745/)

LOINC® is a registered trademark of Regenstrief Institute, Inc.

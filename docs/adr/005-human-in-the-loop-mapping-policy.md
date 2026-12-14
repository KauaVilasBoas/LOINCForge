# 005. A mapping is accepted only by an explicit policy or a person

- Status: Accepted
- Date: 2026-12-14

## Context

A wrong LOINC code changes how a result is read: glucose in serum mapped as glucose in whole blood, or a mass
concentration (mg/dL) taken for a substance concentration (mmol/L). A model's confidence can be miscalibrated, and
labs must be able to show who decided each mapping and why. At the same time, reviewing every test by hand is what
the RELMA tool already offers; the product's value is in safely skipping the obvious ones.

## Decision

- A suggestion becomes a mapping in only two ways:
  1. The tenant's auto-accept policy, a Specification that requires all of: calibrated confidence at or above the
     tenant's threshold; the local specimen consistent with the LOINC System axis; the local unit compatible (UCUM)
     with the LOINC Property axis; the test not on the tenant's always-review list.
  2. A person's decision in the review queue: approve, choose another candidate, reject, or "no LOINC applies".
- Auto-accept starts off for a new tenant. The threshold is set from the evals for a target precision of at least
  95% on accepted mappings, never guessed.
- Every decision records who or which policy version decided, when, the engine and model versions, and the LOINC
  version. Auto-accepted mappings can be reviewed and reversed, with the reversal recorded.
- "Rejected" and "no LOINC applies" are first-class outcomes, not missing data.

## Consequences

- More review work at the start; the auto-accept rate and its measured precision become product metrics.
- The audit trail grows with every decision and is part of the export.
- The policy is testable on its own, case by case, because it is a Specification.

## Alternatives considered

- Auto-accept the top candidate above a fixed score: simple, but unsafe while scores are uncalibrated.
- Always manual: safe, but no better than the free tool labs already have.

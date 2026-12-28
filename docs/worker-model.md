# Worker model (decision D1)

Date: 2026-10-24.

## Decision

**The agency employs clinicians as W-2 per diem staff and bills facilities.** This is how staffing
agencies run per diem work today: the clinician is the agency's employee for the shift, the agency
bills the facility at the bill rate and pays the clinician at the pay rate through payroll.

The data model stores `WorkerTypeConstants` on `clinician` so the choice is explicit and
queryable, and so a different model can be added without a schema change. **The proof of concept is
built and described as W-2 only.** Nothing in this repo creates or treats a clinician as an
independent contractor: `WorkerTypeConstants.Contractor1099` exists as an enum value for
data-model completeness and is rejected by the clinician service in the POC.

## Why not an independent-contractor gig app

An app where clinicians pick up shifts as contractors carries **worker-classification risk** that
varies by state (ABC tests, the IRS common-law test, state agency rulings). The facts that decide
classification - control over how and when work is done, the ability to set one's own rate, whether
the work is part of the business's usual course - are exactly the things a shift marketplace
shapes: the platform sets the rate, the shift, the location and the check-in rules.

## This is a legal question, not an engineering one

> **Worker classification must go to counsel before any real launch.** Nothing in this repository
> is legal advice, and no engineering choice here settles it. The W-2 model is the conservative
> recommendation, not a determination.

## What W-2 implies for this POC

| Area | Consequence |
|---|---|
| Pay | The marketplace stores a pay rate per shift. It never calculates pay or withholds anything; payroll and tax belong to Timesheets and the payroll provider it exports to. |
| Cancellations and reliability | A clinician cancelling late or not showing up produces a reliability event, which is a scheduling signal. Whether any consequence beyond that is lawful for an employee is for counsel and HR. |
| Rates | A facility may add a visible incentive to a hard-to-fill shift; the base rate is never changed silently (D8). |
| Overtime | Per diem hours can still accumulate across a week. Overtime is Timesheets' job (its rule engine runs on the pushed one-shift assignment), so this project records times and rates only. |
| Scope | Multi-state employment (a clinician working shifts in several states) raises state payroll registration questions. Out of scope here; noted for counsel. |

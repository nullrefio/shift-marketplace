import type { EarningLine } from './api'

/** What a clinician sees for each stage of a shift's pay. */
const STAGE_NOTES: Record<string, string> = {
  Booked: 'Not worked yet',
  Worked: 'Waiting for the facility to sign off',
  SignedOff: 'Ready for instant pay',
  Advanced: 'Paid early, the rest follows with payroll',
  Paid: 'Paid with payroll',
}

export function stageNote(status: string): string {
  return STAGE_NOTES[status] ?? ''
}

/** The shifts instant pay can cover, in the order they are shown. */
export function advanceable(lines: EarningLine[]): EarningLine[] {
  return lines.filter((l) => l.canAdvance)
}

export type AdvanceQuote = { amount: number; fee: number; net: number }

/** The amount, fee and what lands on the card for the chosen shifts. Cents are kept exact by working in whole cents. */
export function quote(
  lines: EarningLine[],
  chosen: ReadonlySet<string>,
  fee: number,
): AdvanceQuote {
  const cents = lines
    .filter((l) => l.canAdvance && chosen.has(l.bookingId))
    .reduce((sum, l) => sum + Math.round(l.advanceLimit * 100), 0)
  const feeCents = cents > 0 ? Math.round(fee * 100) : 0
  return { amount: cents / 100, fee: feeCents / 100, net: Math.max(0, cents - feeCents) / 100 }
}

/** Whether the chosen amount is enough to request, and if not, why. */
export function advanceProblem(q: AdvanceQuote, minimum: number): string | null {
  if (q.amount <= 0) return 'Choose at least one shift.'
  if (q.amount < minimum) return `Instant pay starts at $${minimum}.`
  return null
}

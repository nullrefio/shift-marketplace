import type { BudgetLine, Discipline, SavingsPeriod } from './api'
import { humanize } from './format'

export const PERIOD_LABELS: Record<string, string> = {
  Month: 'This month',
  Quarter: 'This quarter',
  YearToDate: 'Year to date',
}

/** "Registered nurse and Respiratory therapist" for the disciplines that still need a baseline. */
export function listDisciplines(disciplines: readonly Discipline[]): string {
  const names = disciplines.map((d) => humanize(d))
  if (names.length <= 1) return names.join('')
  return `${names.slice(0, -1).join(', ')} and ${names[names.length - 1]}`
}

/** Projected month-end as a percent of the budget, for the meter (can go past 100). */
export function budgetPercent(line: BudgetLine): number | null {
  return line.projectedPercentOfBudget ?? null
}

/** One sentence for a savings figure: what was paid, what the same hours would have cost, and the difference. */
export function savingsSentence(p: SavingsPeriod, money: (n: number | null | undefined) => string) {
  if (p.savings == null || p.baselineCost == null) return null
  const saved = p.savings >= 0
  return `${money(Math.abs(p.savings))} ${saved ? 'less' : 'more'} than the baseline of ${money(p.baselineCost)} for the same hours`
}

/** The first day of the month for an `<input type="month">` value (`2026-10`). */
export function monthStart(input: string): string {
  return `${input}-01`
}

export function currentMonthInput(today: string): string {
  return today.slice(0, 7)
}

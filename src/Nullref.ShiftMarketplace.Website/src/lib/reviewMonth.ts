/** The month a business review opens on, and the dates a compliance export starts with. Months are `yyyy-MM`, as in the review's URL. */

/** The month before `today`: the last full month, which is what a review is normally about. */
export function lastFullMonth(today: string): string {
  const [y, m] = today.split('-').map(Number)
  return m === 1 ? `${y - 1}-12` : `${y}-${String(m - 1).padStart(2, '0')}`
}

/** The month `today` is in, the latest a review can be opened for. */
export function thisMonth(today: string): string {
  return today.slice(0, 7)
}

/** First and last calendar day of a `yyyy-MM` month. */
export function monthBounds(month: string): { from: string; to: string } {
  const [y, m] = month.split('-').map(Number)
  const last = new Date(Date.UTC(y, m, 0)).getUTCDate()
  return { from: `${month}-01`, to: `${month}-${String(last).padStart(2, '0')}` }
}

/** The last `count` months up to and including `today`'s, newest first, as `yyyy-MM`. */
export function recentMonths(today: string, count = 24): string[] {
  const [y, m] = today.split('-').map(Number)
  return Array.from({ length: count }, (_, i) => {
    const t = new Date(Date.UTC(y, m - 1 - i, 1))
    return `${t.getUTCFullYear()}-${String(t.getUTCMonth() + 1).padStart(2, '0')}`
  })
}

const MONTH_NAMES = [
  'January',
  'February',
  'March',
  'April',
  'May',
  'June',
  'July',
  'August',
  'September',
  'October',
  'November',
  'December',
]

/** `2026-10` -> `October 2026`. */
export function monthName(month: string): string {
  const [y, m] = month.split('-').map(Number)
  return `${MONTH_NAMES[m - 1]} ${y}`
}

export function isMonth(text: string | undefined): text is string {
  return !!text && /^\d{4}-(0[1-9]|1[0-2])$/.test(text)
}

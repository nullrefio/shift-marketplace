import type {
  EscalationAction,
  EscalationStep,
  SaveEscalationPolicy,
  SaveEscalationStep,
} from './api'

/** What each step of an escalation plan can do, in the order a plan usually lists them. */
export const ESCALATION_ACTIONS: {
  action: Exclude<EscalationAction, 'Unknown'>
  label: string
  amountLabel?: string
}[] = [
  { action: 'Favorites', label: 'Offer to my favourites' },
  { action: 'FloatPool', label: 'Offer to the float pool' },
  { action: 'Agency', label: 'Offer to all eligible clinicians' },
  { action: 'WidenRadius', label: 'Widen the travel radius', amountLabel: 'Percent wider' },
  { action: 'AddIncentive', label: 'Add an incentive', amountLabel: 'Dollars per shift' },
  { action: 'AlertStaff', label: 'Alert the agency team' },
]

/** A step as it is edited: times in hours (text, so a half-typed number is not lost), blank for none. */
export interface StepDraft {
  action: Exclude<EscalationAction, 'Unknown'>
  afterPostHours: string
  beforeStartHours: string
  amount: string
}

const hours = (minutes: number | null | undefined) =>
  minutes == null ? '' : String(Math.round((minutes / 60) * 100) / 100)

export function toDraft(step: EscalationStep): StepDraft {
  return {
    action: step.action as StepDraft['action'],
    afterPostHours: hours(step.minutesAfterPost),
    beforeStartHours: hours(step.minutesBeforeStart),
    amount: step.amount ? String(step.amount) : '',
  }
}

const minutes = (text: string): number | null => {
  const value = Number(text)
  return text.trim() === '' || Number.isNaN(value) ? null : Math.round(value * 60)
}

export function toSave(
  draft: StepDraft[],
  isEnabled: boolean,
  incentiveCap: number,
): SaveEscalationPolicy {
  return {
    isEnabled,
    incentiveCap,
    steps: draft.map((d): SaveEscalationStep => ({
      action: d.action,
      minutesAfterPost: minutes(d.afterPostHours),
      minutesBeforeStart: minutes(d.beforeStartHours),
      amount: d.action === 'WidenRadius' || d.action === 'AddIncentive' ? Number(d.amount) || 0 : 0,
    })),
  }
}

const span = (m: number) => {
  if (m === 0) return null
  if (m % 1440 === 0) return `${m / 1440} ${m === 1440 ? 'day' : 'days'}`
  if (m % 60 === 0) return `${m / 60} ${m === 60 ? 'hour' : 'hours'}`
  if (m < 60) return `${m} minutes`
  return `${Math.round((m / 60) * 10) / 10} hours`
}

/** "As soon as it is posted", "2 hours after posting, or 2 days before it starts, whichever is first". */
export function describeTiming(
  afterPost: number | null | undefined,
  beforeStart: number | null | undefined,
): string {
  const after =
    afterPost == null
      ? null
      : afterPost === 0
        ? 'as soon as it is posted'
        : `${span(afterPost)} after posting`
  const before = beforeStart == null ? null : `${span(beforeStart)} before it starts`
  if (after && before) return `${after}, or ${before}, whichever comes first`
  return after ?? before ?? 'no time set'
}

import type { Swap } from './api'

/** What a swap's status means to the clinician who offered it. */
export function offerStatusText(swap: Pick<Swap, 'status' | 'takenBy' | 'needsApproval'>): string {
  switch (swap.status) {
    case 'Open':
      return 'Offered to your colleagues. The shift stays yours until someone takes it.'
    case 'PendingApproval':
      return `${swap.takenBy ?? 'A colleague'} took it. Waiting for the facility to approve; the shift is still yours.`
    case 'Completed':
      return `${swap.takenBy ?? 'A colleague'} has the shift.`
    default:
      return 'Not taken. The shift stayed with you.'
  }
}

/** What a swap's status means to the clinician who took it. */
export function takenStatusText(
  swap: Pick<Swap, 'status' | 'needsApproval' | 'offeredBy'>,
): string {
  switch (swap.status) {
    case 'PendingApproval':
      return `Waiting for the facility to approve taking over from ${swap.offeredBy}.`
    case 'Completed':
      return `Yours, taken over from ${swap.offeredBy}.`
    default:
      return `The swap with ${swap.offeredBy} did not go through.`
  }
}

/** One line telling a clinician what happens when they take a swapped shift. */
export function takeConsequence(needsApproval: boolean): string {
  return needsApproval
    ? 'The facility has to approve this swap. Until it does, the shift stays with the colleague who offered it.'
    : 'The shift becomes yours straight away.'
}

/** Swaps still in play (offered or waiting for the facility), as opposed to finished ones. */
export function isLive(swap: Pick<Swap, 'status'>): boolean {
  return swap.status === 'Open' || swap.status === 'PendingApproval'
}

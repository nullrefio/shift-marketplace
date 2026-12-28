import type { UnmetRequirement } from './api'
import { humanize } from './format'

/** How an unmet requirement is worded for agency staff: the requirement's name, then the engine's own explanation. */
export function reasonText(unmet: UnmetRequirement): string {
  return `${humanize(unmet.requirement)}: ${unmet.message}`
}

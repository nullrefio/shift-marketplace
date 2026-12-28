export interface NavLinkItem {
  to: string
  label: string
  group: string
}

export type NavEntry =
  { kind: 'link'; link: NavLinkItem } | { kind: 'group'; label: string; links: NavLinkItem[] }

/** Up to this many links the header shows them all in one row; more than that and they fold into one menu per group. */
export const FLAT_NAV_LIMIT = 8

/**
 * What the header shows for the links one person may use. A short list stays flat; a long one folds into a menu per group, in the order the
 * groups first appear, and a group with a single link is just that link.
 */
export function navEntries(links: NavLinkItem[]): NavEntry[] {
  if (links.length <= FLAT_NAV_LIMIT) return links.map((link) => ({ kind: 'link', link }))
  const order: string[] = []
  const byGroup = new Map<string, NavLinkItem[]>()
  for (const link of links) {
    if (!byGroup.has(link.group)) order.push(link.group)
    byGroup.set(link.group, [...(byGroup.get(link.group) ?? []), link])
  }
  return order.map((label): NavEntry => {
    const group = byGroup.get(label)!
    return group.length === 1
      ? { kind: 'link', link: group[0] }
      : { kind: 'group', label, links: group }
  })
}

/** A link whose path is the start of another visible link's path matches that exact path only, so "/credentials" is not lit on "/credentials/review". */
export function matchesExactly(link: NavLinkItem, all: NavLinkItem[]): boolean {
  return all.some((other) => other.to !== link.to && other.to.startsWith(link.to + '/'))
}

export function isActive(link: NavLinkItem, pathname: string, all: NavLinkItem[]): boolean {
  return matchesExactly(link, all)
    ? pathname === link.to
    : pathname === link.to || pathname.startsWith(link.to + '/')
}

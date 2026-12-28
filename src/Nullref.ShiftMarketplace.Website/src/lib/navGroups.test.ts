import { describe, expect, it } from 'vitest'
import { FLAT_NAV_LIMIT, isActive, navEntries, type NavLinkItem } from './navGroups'

const link = (to: string, group: string): NavLinkItem => ({ to, label: to, group })

describe('navEntries', () => {
  it('keeps a short list flat', () => {
    const links = Array.from({ length: FLAT_NAV_LIMIT }, (_, i) => link(`/a${i}`, 'Work'))
    expect(navEntries(links).every((e) => e.kind === 'link')).toBe(true)
  })

  it('folds a long list into groups in order of first appearance', () => {
    const links = [
      link('/a', 'Work'),
      link('/b', 'Money'),
      link('/c', 'Work'),
      ...Array.from({ length: 7 }, (_, i) => link(`/x${i}`, 'Setup')),
    ]
    const entries = navEntries(links)
    expect(entries.map((e) => (e.kind === 'group' ? e.label : e.link.to))).toEqual([
      'Work',
      '/b',
      'Setup',
    ])
    expect(entries[0]).toMatchObject({ kind: 'group', links: [{ to: '/a' }, { to: '/c' }] })
  })
})

describe('isActive', () => {
  const all = [
    link('/credentials', 'Compliance'),
    link('/credentials/review', 'Compliance'),
    link('/board', 'Work'),
  ]
  it('lights a parent path only on itself when a child link exists', () => {
    expect(isActive(all[0], '/credentials', all)).toBe(true)
    expect(isActive(all[0], '/credentials/review', all)).toBe(false)
    expect(isActive(all[1], '/credentials/review', all)).toBe(true)
  })
  it('lights a link on its sub-pages otherwise', () => {
    expect(isActive(all[2], '/board/123', all)).toBe(true)
    expect(isActive(all[2], '/schedule', all)).toBe(false)
  })
})

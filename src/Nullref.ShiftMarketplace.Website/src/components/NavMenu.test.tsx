import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { NavMenu } from './NavMenu'
import type { NavLinkItem } from '../lib/navGroups'

const links: NavLinkItem[] = [
  { to: '/credentials', label: 'My credentials', group: 'Compliance' },
  { to: '/credentials/review', label: 'Credential review', group: 'Compliance' },
]

function show(path = '/audit') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <NavMenu label="Compliance" links={links} visible={links} />
    </MemoryRouter>,
  )
}

describe('NavMenu', () => {
  it('opens and closes from its button', () => {
    show()
    const button = screen.getByRole('button', { name: /Compliance/ })
    expect(button.getAttribute('aria-expanded')).toBe('false')
    expect(screen.queryByRole('link', { name: 'Credential review' })).toBeNull()
    fireEvent.click(button)
    expect(button.getAttribute('aria-expanded')).toBe('true')
    expect(screen.getByRole('link', { name: 'Credential review' })).toBeTruthy()
    fireEvent.click(button)
    expect(screen.queryByRole('link', { name: 'Credential review' })).toBeNull()
  })

  it('closes on Escape', () => {
    show()
    fireEvent.click(screen.getByRole('button', { name: /Compliance/ }))
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.queryByRole('link', { name: 'My credentials' })).toBeNull()
  })

  it('is marked active when one of its pages is open', () => {
    show('/credentials/review')
    expect(screen.getByRole('button', { name: /Compliance/ }).hasAttribute('data-active')).toBe(
      true,
    )
  })

  it('is not active on another page', () => {
    show('/audit')
    expect(screen.getByRole('button', { name: /Compliance/ }).hasAttribute('data-active')).toBe(
      false,
    )
  })
})

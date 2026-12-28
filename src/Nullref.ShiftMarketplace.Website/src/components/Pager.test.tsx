import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { Pager, PartialListNote } from './ui'

describe('Pager', () => {
  it('says which rows are on the page and moves between pages', async () => {
    const onPage = vi.fn()
    render(<Pager pageNumber={2} pageSize={25} totalItems={60} onPage={onPage} />)

    expect(screen.getByText('Showing 26-50 of 60')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))
    expect(onPage).toHaveBeenCalledWith(3)
    await userEvent.click(screen.getByRole('button', { name: 'Previous' }))
    expect(onPage).toHaveBeenCalledWith(1)
  })

  it('stops at the first and last page, and ends the last range at the total', () => {
    const { rerender } = render(
      <Pager pageNumber={1} pageSize={25} totalItems={60} onPage={vi.fn()} />,
    )
    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled()

    rerender(<Pager pageNumber={3} pageSize={25} totalItems={60} onPage={vi.fn()} />)
    expect(screen.getByText('Showing 51-60 of 60')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled()
  })

  it('shows no buttons for a single page and nothing for an empty list', () => {
    const { container, rerender } = render(
      <Pager pageNumber={1} pageSize={25} totalItems={3} onPage={vi.fn()} />,
    )
    expect(screen.getByText('Showing 1-3 of 3')).toBeInTheDocument()
    expect(screen.queryByRole('button')).toBeNull()

    rerender(<Pager pageNumber={1} pageSize={25} totalItems={0} onPage={vi.fn()} />)
    expect(container).toBeEmptyDOMElement()
  })
})

describe('PartialListNote', () => {
  it('only speaks when the window holds more than was loaded', () => {
    const { container, rerender } = render(<PartialListNote shown={500} total={500} />)
    expect(container).toBeEmptyDOMElement()

    rerender(<PartialListNote shown={500} total={650} />)
    expect(screen.getByRole('note')).toHaveTextContent('Showing the newest 500 of 650')
  })
})

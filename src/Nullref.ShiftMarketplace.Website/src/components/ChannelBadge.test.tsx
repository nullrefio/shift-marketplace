import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ChannelBadge } from './ChannelBadge'

describe('ChannelBadge', () => {
  it.each([
    ['Email', 'Email'],
    ['Sms', 'Text message'],
    ['Push', 'Push'],
    ['InApp', 'In app'],
  ] as const)('%s reads %s, so the icon is never the only signal', (channel, words) => {
    render(<ChannelBadge channel={channel} />)
    expect(screen.getByText(words, { exact: false })).toBeTruthy()
  })
})

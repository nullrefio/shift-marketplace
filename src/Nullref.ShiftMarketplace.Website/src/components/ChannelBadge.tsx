import { Icon, type IconName } from './Icon'
import { channelLabel } from '../lib/format'
import type { NotificationChannel } from '../lib/api'

const ICONS: Record<NotificationChannel, IconName> = {
  Unknown: 'bell',
  Log: 'bell',
  Email: 'mail',
  Push: 'phone',
  Sms: 'message',
  InApp: 'bell',
}

/** The channel as an icon and a word, so the icon is never the only signal. */
export function ChannelBadge({ channel }: { channel: NotificationChannel }) {
  return (
    <span className="channel">
      <Icon name={ICONS[channel]} size={16} /> {channelLabel(channel)}
    </span>
  )
}

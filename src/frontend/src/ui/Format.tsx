import { Icon, type IconName } from './Icon'

const dateTime = new Intl.DateTimeFormat('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })
const calendarDate = new Intl.DateTimeFormat('en-GB', { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' })
const number = new Intl.NumberFormat('en')

export const formatNumber = (value: number) => number.format(value)

const time = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
export const formatTime = (value: number) => time.format(value)

// MMS uses one currency, the Jordanian dinar, which has three decimals.
export const currency = 'JOD'
const amount = new Intl.NumberFormat('en', { minimumFractionDigits: 3, maximumFractionDigits: 3 })

export function Money({ children }: { children: number }) {
  return <span className="figures">{amount.format(children)}{'\u00a0'}{currency}</span>
}

const formatDateTime = (value: string) => dateTime.format(new Date(value))

// A stored UTC instant in local time. The tooltip gives the exact UTC value.
export function DateTime({ value, empty = 'Not recorded' }: { value: string | null | undefined; empty?: string }) {
  if (!value) return <Empty>{empty}</Empty>
  return <time className="figures" dateTime={value} title={new Date(value).toISOString().slice(0, 19).replace('T', ' ') + ' UTC'}>
    {formatDateTime(value)}
  </time>
}

// A calendar date has no time zone, so it never shifts by a day.
export function CalendarDate({ value }: { value: string | null }) {
  return value ? <time className="figures" dateTime={value}>{calendarDate.format(new Date(value + 'T00:00:00Z'))}</time>
    : <Empty>Not recorded</Empty>
}

// The same date as a small calendar leaf, for lists that people scan by day.
export function DateLeaf({ value, tone }: { value: string; tone: Tone }) {
  const [day, ...rest] = calendarDate.format(new Date(value + 'T00:00:00Z')).split(' ')
  return <time className={'leaf tone-' + tone} dateTime={value}><b>{day}</b> {rest.join(' ')}</time>
}

export function duration(seconds: number) {
  const minutes = Math.floor(seconds / 60)
  if (minutes < 1) return 'Less than 1 min'
  const parts = [[Math.floor(minutes / 1440), 'd'], [Math.floor(minutes / 60) % 24, 'h'], [minutes % 60, 'min']] as const
  return parts.filter(([value]) => value).map(([value, unit]) => formatNumber(value) + ' ' + unit).join(' ')
}

// Zero means that the equipment was never stopped.
export function Downtime({ seconds }: { seconds: number }) {
  return seconds ? <span className="figures">{duration(seconds)}</span> : <Empty>None</Empty>
}

export function Empty({ children = 'Not provided' }: { children?: string }) {
  return <span className="empty-value">{children}</span>
}

// Text entered by a person. Isolation keeps Arabic and English from reordering each other.
export function UserText({ children, block = false }: { children: string | null | undefined; block?: boolean }) {
  if (!children) return <Empty />
  return block ? <p className="user-block" dir="auto">{children}</p> : <bdi className="user-text">{children}</bdi>
}

// A long address may break after the @, never inside a word.
export function EmailAddress({ children, className }: { children: string; className?: string }) {
  const [name, domain] = children.split('@')
  return <bdi className={className} dir="ltr">{name}@<wbr />{domain}</bdi>
}

export function AssetTag({ children }: { children: string }) {
  return <bdi className="asset-tag" dir="auto">{children}</bdi>
}

export function RecordId({ children }: { children: number }) {
  return <span className="record-id" dir="ltr">#{children}</span>
}

// The last text names what a status still waits for. Only completed work has one: a review ends it (BR-06).
const statuses = {
  Operational: ['Operational', 'good', 'check'],
  UnderMaintenance: ['Under maintenance', 'caution', 'wrench'],
  OutOfService: ['Out of service', 'danger', 'close'],
  Pending: ['Pending', 'caution', 'clock'],
  Approved: ['Approved', 'good', 'check'],
  Rejected: ['Rejected', 'danger', 'close'],
  Assigned: ['Assigned', 'quiet', 'user'],
  InProgress: ['In progress', 'caution', 'wrench'],
  Completed: ['Completed', 'good', 'check', 'Awaiting review'],
  Reviewed: ['Reviewed', 'quiet', 'lock'],
  Overdue: ['Overdue', 'danger', 'alert'],
  Upcoming: ['Upcoming', 'good', 'calendar'],
  Exceeded: ['Alert', 'danger', 'alert'],
  WithinThreshold: ['Within threshold', 'good', 'check'],
  Active: ['Active', 'good', 'check'],
  Inactive: ['Inactive', 'quiet', 'minus'],
} as const satisfies Record<string, readonly [string, Tone, IconName, string?]>

export type Tone = 'good' | 'caution' | 'danger' | 'quiet'
export type StatusName = keyof typeof statuses

export const statusLabel = (status: StatusName) => statuses[status][0]

// Totals and filters have room for one short name, so they show what the records wait for.
export function statusGroup(status: StatusName) {
  const [label, , , waiting] = statuses[status] as readonly [string, Tone, IconName, string?]
  return waiting ?? label
}

export function StatusBadge({ status }: { status: StatusName }) {
  const [label, tone, icon, waiting] = statuses[status] as readonly [string, Tone, IconName, string?]
  const badge = <span className={'status tone-' + tone}><Icon name={icon} size={13} />{label}</span>
  return waiting ? <span className="status-pair">{badge} <span className="status-waiting"><Icon name="clock" size={13} />{waiting}</span></span> : badge
}

// The word carries the meaning. High only stands out more.
export function Priority({ children }: { children: string }) {
  return <span className={'priority' + (children === 'High' ? ' priority-high' : '')}>{children}</span>
}

// A round icon for timelines and service state. Text beside it carries the meaning.
export function StatusMark({ tone, icon }: { tone: Tone; icon: IconName }) {
  return <span className={'timeline-mark tone-' + tone}><Icon name={icon} size={15} /></span>
}

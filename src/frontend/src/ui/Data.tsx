import { useEffect, useRef, useState, type ReactNode } from 'react'
import { pageSizes, useRouter } from '../router'
import { IconButton } from './Button'
import { formatNumber, type Tone } from './Format'
import { Icon } from './Icon'

export interface Back { href: string; label: string }

export const backText = ({ label }: Back) => 'Back to ' + label.toLowerCase()

export function PageHeader({ title, status, actions, back }: {
  title: ReactNode
  status?: ReactNode
  actions?: ReactNode
  back?: Back
}) {
  const { moved } = useRouter()
  const heading = useRef<HTMLHeadingElement>(null)
  // Announce the new page to keyboard and screen reader users after navigation.
  useEffect(() => { if (moved) heading.current?.focus({ preventScroll: true }) }, [])
  return <header className="page-header">
    {back && <div className="page-back"><a className="back-link" href={back.href}><Icon name="left" size={16} />{backText(back)}</a></div>}
    <div className="page-title">
      <h1 ref={heading} tabIndex={-1}>{title}</h1>
      {status}
    </div>
    {actions && <div className="page-actions">{actions}</div>}
  </header>
}

// The page heading is a safe place for the focus when the used control disappears.
export const focusHeading = () => document.querySelector<HTMLElement>('#content h1')?.focus({ preventScroll: true })

// A refused action is explained at the top of the page, which can be far above the control that was used.
export function showRefusal() {
  focusHeading()
  window.scrollTo(0, 0)
}

export function Panel({ title, children, actions, className = '' }: { title?: string; children: ReactNode; actions?: ReactNode; className?: string }) {
  return <section className={('panel ' + className).trim()}>
    {title && <header className="panel-head"><h2>{title}</h2>{actions}</header>}
    {children}
  </section>
}

export function Facts({ items, figures }: { items: [string, ReactNode, 'wide'?][]; figures?: boolean }) {
  return <dl className={'facts' + (figures ? ' facts-figures' : '')}>
    {items.map(([label, value, wide]) => <div key={label} className={wide && 'facts-wide'}><dt>{label}</dt><dd>{value}</dd></div>)}
  </dl>
}

export interface Metric {
  key: string
  label: string
  value?: number
  tone?: Tone
  /** Something waits for action while the value is above zero. The dashboard board lights this status. */
  alert?: boolean
}

// Counts double as filters, or as links when href is set. Without either they are plain figures.
// The bar shows how the statuses share the total. An active filter dims the other statuses.
export function Metrics({ label, items, active, onSelect, href, error, retry, bar = true }: {
  label: string
  items: Metric[]
  active?: string
  onSelect?: (key: string) => void
  href?: (key: string) => string
  error?: string
  retry?: () => void
  bar?: boolean
}) {
  if (error) return <p className="metrics-error">Totals are unavailable. <button type="button" className="text-button" onClick={retry}>Try again</button></p>
  const parts = items.filter(item => item.tone && item.value)
  return <div className={'metrics metrics-' + items.length} role="group" aria-label={label}>
    <div className="metrics-cells">
      {items.map(item => {
        const key = item.key || 'all'
        const look = 'metric' + (item.alert && item.value ? ' metric-lit' : '')
        const content = <>
          <span className="metric-label">{item.tone && <i className={'mark mark-' + item.tone} />}{item.label}</span>
          <span className="metric-value">{item.value === undefined ? <i className="metric-wait" /> : formatNumber(item.value)}</span>
        </>
        if (href) return <a key={key} className={look} href={href(item.key)}>{content}</a>
        if (!onSelect) return <div key={key} className={look + ' metric-plain'}>{content}</div>
        return <button key={key} type="button" className={look} aria-pressed={active === item.key}
          onClick={() => onSelect(item.key)}>{content}</button>
      })}
    </div>
    {bar && <div className="metrics-bar" aria-hidden="true">
      {parts.map(item => <i key={item.key} className={'mark-' + item.tone + (active && active !== item.key ? ' mark-dim' : '')} style={{ flexGrow: item.value }} />)}
    </div>}
  </div>
}

export function SearchField({ label, value, onSearch, placeholder }: {
  label: string
  value: string
  onSearch: (value: string) => void
  placeholder?: string
}) {
  const [text, setText] = useState(value)
  const sent = useRef(value)
  const latest = useRef(onSearch)
  latest.current = onSearch

  // Follow changes made elsewhere, such as Clear filters or Back.
  useEffect(() => {
    if (value !== sent.current) {
      sent.current = value
      setText(value)
    }
  }, [value])

  useEffect(() => {
    const next = text.trim()
    if (next === sent.current) return
    const timer = window.setTimeout(() => { sent.current = next; latest.current(next) }, 300)
    return () => window.clearTimeout(timer)
  }, [text])

  // Not a wrapping label: the name of the clear button would become part of the field name.
  return <div className="search">
    <Icon name="search" />
    <input className="control" type="search" value={text} maxLength={200} dir="auto" aria-label={label}
      placeholder={placeholder ?? label} onChange={event => setText(event.target.value)} />
    {text && <IconButton icon="close" label={'Clear ' + label.toLowerCase()} onClick={event => {
      setText('')
      event.currentTarget.parentElement?.querySelector('input')?.focus()
    }} />}
  </div>
}

export function FilterSelect({ label, value, options, onChange }: {
  label: string
  value: string
  options: readonly (readonly [string, string])[]
  onChange: (value: string) => void
}) {
  return <label className="filter">
    <span className="filter-label">{label}</span>
    <span className="select">
      <select className="control" value={value} onChange={event => onChange(event.target.value)}>
        {options.map(([key, text]) => <option key={key} value={key}>{text}</option>)}
      </select>
      <Icon name="down" />
    </span>
  </label>
}

export interface Column<T> {
  header: string
  cell: (row: T) => ReactNode
  kind?: 'title' | 'actions'
  width?: string
}

// In a narrow list each row becomes a labelled card. Explicit roles keep the table semantics there.
export function DataTable<T>({ caption, columns, rows, rowKey, busy }: {
  caption: string
  columns: Column<T>[]
  rows: T[]
  rowKey: (row: T) => number
  busy: boolean
}) {
  return <table className="data-table" role="table" aria-busy={busy}>
    <caption className="visually-hidden">{caption}</caption>
    <colgroup>{columns.map(column => <col key={column.header} style={{ width: column.width }} />)}</colgroup>
    <thead role="rowgroup"><tr role="row">
      {columns.map(column => <th key={column.header} role="columnheader" scope="col" className={column.kind && 'cell-' + column.kind}>{column.header}</th>)}
    </tr></thead>
    <tbody role="rowgroup">
      {rows.map(row => <tr key={rowKey(row)} role="row">
        {columns.map(column => <td key={column.header} role="cell" className={column.kind && 'cell-' + column.kind}
          data-label={column.kind ? undefined : column.header}>{column.cell(row)}</td>)}
      </tr>)}
    </tbody>
  </table>
}

// First, last and the pages around the current one. Zero marks a gap.
function pageNumbers(page: number, last: number) {
  const wanted = [1, page - 1, page, page + 1, last]
  if (page <= 3) wanted.push(2, 3, 4)
  if (page >= last - 2) wanted.push(last - 1, last - 2, last - 3)
  const pages = [...new Set(wanted)].filter(value => value >= 1 && value <= last).sort((a, b) => a - b)
  return pages.flatMap((value, index) => {
    const gap = value - (pages[index - 1] ?? 0)
    return gap === 2 ? [value - 1, value] : gap > 2 ? [0, value] : [value]
  })
}

// The page ends use aria-disabled, so a focused button keeps the focus when it reaches the end.
export function Pagination({ label, page, pageSize, total, disabled, onPage, onPageSize }: {
  label: string
  page: number
  pageSize: number
  total: number
  disabled?: boolean
  onPage: (page: number) => void
  onPageSize?: (size: number) => void
}) {
  const last = Math.max(1, Math.ceil(total / pageSize))
  if (!total) return null
  const from = Math.min((page - 1) * pageSize + 1, total)
  const to = Math.min(page * pageSize, total)
  const numbers = pageNumbers(page, last)
  return <nav className="pagination" aria-label={label + ' pages'}>
    <p className="pagination-range"><b>{formatNumber(from)}–{formatNumber(to)}</b> of <b>{formatNumber(total)}</b></p>
    {onPageSize && <label className="pagination-size">
      <span>Rows per page</span>
      <span className="select"><select className="control" value={pageSize} disabled={disabled}
        onChange={event => onPageSize(Number(event.target.value))}>
        {pageSizes.map(size => <option key={size} value={size}>{size}</option>)}
      </select><Icon name="down" /></span>
    </label>}
    {last > 1 && <ul className="pagination-pages">
      <li><IconButton icon="left" label="Previous page" aria-disabled={disabled || page <= 1}
        onClick={() => { if (!disabled && page > 1) onPage(page - 1) }} /></li>
      {numbers.map((number, index) => number
        ? <li key={number}>
          <button type="button" className="page-button" aria-label={'Page ' + number} aria-current={number === page ? 'page' : undefined}
            disabled={disabled} onClick={() => onPage(number)}>{formatNumber(number)}</button></li>
        : <li key={'gap' + index} className="page-gap" aria-hidden="true">…</li>)}
      <li><IconButton icon="right" label="Next page" aria-disabled={disabled || page >= last}
        onClick={() => { if (!disabled && page < last) onPage(page + 1) }} /></li>
    </ul>}
  </nav>
}

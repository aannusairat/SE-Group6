import { useEffect, useRef, useState, type ReactNode } from 'react'
import type { User } from './api'
import { useRouter } from './router'
import { IconButton } from './ui/Button'
import { Dialog } from './ui/Dialog'
import { Icon, Wordmark, type IconName } from './ui/Icon'

type Role = User['role']
interface Destination { section: string; label: string; icon: IconName; group: string; roles: Role[] }

const everyone: Role[] = ['Administrator', 'Supervisor', 'Technician']

// One list drives the navigation, breadcrumbs and access messages. The server enforces access.
export const destinations: Destination[] = [
  { section: 'dashboard', label: 'Dashboard', icon: 'dashboard', group: 'Overview', roles: ['Administrator', 'Supervisor'] },
  { section: 'reports', label: 'Reports', icon: 'report', group: 'Overview', roles: ['Administrator', 'Supervisor'] },
  { section: 'work-orders', label: 'My work orders', icon: 'wrench', group: 'Operations', roles: ['Technician'] },
  { section: 'requests', label: 'Maintenance requests', icon: 'requests', group: 'Operations', roles: ['Supervisor'] },
  { section: 'requests', label: 'My maintenance requests', icon: 'requests', group: 'Operations', roles: ['Technician'] },
  { section: 'work-orders', label: 'Work orders', icon: 'wrench', group: 'Operations', roles: ['Supervisor'] },
  { section: 'schedules', label: 'Preventive maintenance', icon: 'calendar', group: 'Operations', roles: ['Supervisor'] },
  { section: 'spare-parts', label: 'Spare parts', icon: 'wrench', group: 'Operations', roles: ['Administrator', 'Supervisor'] },
  { section: 'monitoring', label: 'Sensor monitoring', icon: 'alert', group: 'Operations', roles: ['Administrator', 'Supervisor'] },
  { section: 'equipment', label: 'Equipment', icon: 'equipment', group: 'Operations', roles: everyone },
  { section: 'users', label: 'Users', icon: 'users', group: 'Administration', roles: ['Administrator'] },
  { section: 'activity', label: 'Activity log', icon: 'activity', group: 'Administration', roles: ['Administrator'] },
  { section: 'facility', label: 'Facility', icon: 'facility', group: 'Settings', roles: ['Administrator'] },
  { section: 'account', label: 'My account', icon: 'user', group: 'Settings', roles: everyone },
]

export const landing: Record<Role, string> = { Administrator: 'dashboard', Supervisor: 'dashboard', Technician: 'work-orders' }

export const destinationFor = (role: Role, section: string) =>
  destinations.find(item => item.section === section && item.roles.includes(role))

function initials(name: string) {
  const words = name.trim().split(/\s+/)
  const letters = [words[0], words.length > 1 ? words[words.length - 1] : ''].map(word => [...word][0] ?? '')
  // Joined Arabic initials read as a word, so show the first letter only.
  return /\p{Script=Latin}/u.test(letters[0]) ? letters.join('').toUpperCase() : letters[0]
}

export function Avatar({ name, large }: { name: string; large?: boolean }) {
  return <span className={'avatar' + (large ? ' avatar-large' : '')} aria-hidden="true">{initials(name)}</span>
}

function Navigation({ user, section, signOut, busy, top, narrow }: {
  user: User
  section: string
  signOut: () => void
  busy: boolean
  top?: ReactNode
  narrow?: boolean
}) {
  const available = destinations.filter(item => item.roles.includes(user.role))
  const groups = [...new Set(available.map(item => item.group))]
  return <div className="nav">
    <div className="nav-brand"><a href={'#' + landing[user.role]} aria-label="MMS home"><Wordmark /></a>{top}</div>
    <nav className="nav-links" aria-label="Main">
      {groups.map(group => <div key={group} className="nav-group">
        <h2>{group}</h2>
        <ul>{available.filter(item => item.group === group).map(item => <li key={item.section}>
          <a className="nav-item" href={'#' + item.section} title={narrow ? item.label : undefined}
            aria-current={item.section === section ? 'page' : undefined}>
            <Icon name={item.icon} /><span>{item.label}</span>
          </a>
        </li>)}</ul>
      </div>)}
    </nav>
    <div className="nav-foot">
      <button type="button" className="nav-item" onClick={signOut} disabled={busy} title={narrow ? 'Sign out' : undefined}>
        <Icon name="signOut" /><span>{busy ? 'Signing out…' : 'Sign out'}</span>
      </button>
    </div>
  </div>
}

function AccountMenu({ user, signOut, busy }: { user: User; signOut: () => void; busy: boolean }) {
  const [open, setOpen] = useState(false)
  const box = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return
    function outside(event: PointerEvent) {
      if (!box.current?.contains(event.target as Node)) setOpen(false)
    }
    document.addEventListener('pointerdown', outside)
    return () => document.removeEventListener('pointerdown', outside)
  }, [open])

  return <div className="account-menu" ref={box}
    onBlur={event => { if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) setOpen(false) }}
    onKeyDown={event => {
      if (event.key !== 'Escape' || !open) return
      setOpen(false)
      box.current?.querySelector('button')?.focus()
    }}>
    <button type="button" className="account-button" aria-expanded={open} aria-controls="account-menu" onClick={() => setOpen(!open)}>
      <Avatar name={user.fullName} />
      <span><span className="visually-hidden">Profile menu for </span><strong dir="auto">{user.fullName}</strong><small>{user.role}</small></span>
      <Icon name="down" size={16} />
    </button>
    {open && <div className="menu" id="account-menu">
      <p className="menu-identity">Signed in as<br /><bdi>{user.email}</bdi></p>
      <ul>
        <li><a className="menu-item" href="#account" onClick={() => setOpen(false)}><Icon name="user" />My account</a></li>
        <li><a className="menu-item" href="#account/password" onClick={() => setOpen(false)}><Icon name="lock" />Change password</a></li>
        <li><button type="button" className="menu-item" disabled={busy} onClick={() => { setOpen(false); signOut() }}>
          <Icon name="signOut" />Sign out</button></li>
      </ul>
    </div>}
  </div>
}

const steps: Record<string, string> = { new: 'New', edit: 'Edit', password: 'Change password', complete: 'Complete' }
const narrowKey = 'mms:narrow-navigation'

function storedNarrow() {
  try { return localStorage.getItem(narrowKey) === '1' } catch { return false }
}

export function Shell({ user, section, signOut, busy, children }: {
  user: User
  section: string
  signOut: () => void
  busy: boolean
  children: ReactNode
}) {
  const { path, listHref } = useRouter()
  const [narrow, setNarrow] = useState(storedNarrow)
  const [drawer, setDrawer] = useState(false)
  const content = useRef<HTMLElement>(null)
  const current = destinationFor(user.role, section)
  const place = path.join('/')

  useEffect(() => { setDrawer(false) }, [place])
  useEffect(() => {
    // The drawer belongs to small screens only.
    const wide = window.matchMedia('(min-width: 1024px)')
    const close = () => setDrawer(false)
    wide.addEventListener('change', close)
    return () => wide.removeEventListener('change', close)
  }, [])

  function toggle() {
    setNarrow(!narrow)
    // A layout preference only. It holds no account data.
    try { localStorage.setItem(narrowKey, narrow ? '0' : '1') } catch { /* Keep it for this visit. */ }
  }

  const trail = path.slice(1).map((step, index) => ({
    label: steps[step] ?? (['requests', 'work-orders', 'schedules'].includes(section) ? '#' + step : 'Details'),
    href: '#' + path.slice(0, index + 2).join('/'),
  }))

  return <div className={'shell' + (narrow ? ' shell-narrow' : '')}>
    <a className="skip-link" href="#content" data-skip onClick={event => { event.preventDefault(); content.current?.focus() }}>Skip to content</a>
    <aside className="sidebar"><Navigation user={user} section={section} signOut={signOut} busy={busy} narrow={narrow} /></aside>
    {drawer && <Dialog title="Navigation" kind="drawer" onClose={() => setDrawer(false)}>
      {/* Close first, so the new page can take the focus. */}
      <div className="drawer-body" onClick={event => { if ((event.target as Element).closest('a')) setDrawer(false) }}>
        <Navigation user={user} section={section} signOut={() => { setDrawer(false); signOut() }} busy={busy}
          top={<IconButton icon="close" label="Close navigation" onClick={() => setDrawer(false)} />} />
      </div>
    </Dialog>}
    <div className="workarea">
      <header className="topbar">
        <div className="topbar-mobile">
          <IconButton icon="menu" label="Open navigation" aria-expanded={drawer} onClick={() => setDrawer(true)} />
          <Wordmark />
        </div>
        <span className="topbar-desktop">
          <IconButton icon="panel" label={narrow ? 'Expand navigation' : 'Collapse navigation'} onClick={toggle} />
        </span>
        <nav className="crumbs" aria-label="Breadcrumb"><ol>
          <li>{current?.group ?? 'MMS'}</li>
          {current && <li>{trail.length ? <a href={listHref(section)}>{current.label}</a> : <span aria-current="page">{current.label}</span>}</li>}
          {trail.map((step, index) => <li key={step.href}>{index < trail.length - 1
            ? <a href={step.href}>{step.label}</a> : <span aria-current="page">{step.label}</span>}</li>)}
        </ol></nav>
        <AccountMenu user={user} signOut={signOut} busy={busy} />
      </header>
      <main className="content" id="content" tabIndex={-1} ref={content}>
        <div className="page" key={place}>{children}</div>
      </main>
    </div>
  </div>
}

import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { Icon, type IconName } from './Icon'

type Kind = 'primary' | 'secondary' | 'quiet' | 'danger'

interface Look {
  kind?: Kind
  small?: boolean
  icon?: IconName
  children: ReactNode
}

const look = (kind: Kind, small: boolean, extra = '') =>
  ('button button-' + kind + (small ? ' button-small ' : ' ') + extra).trim()

export function Button({ kind = 'secondary', small = false, icon, busy = false, disabled, children, className, ...rest }:
  Look & { busy?: boolean } & ButtonHTMLAttributes<HTMLButtonElement>) {
  return <button type="button" {...rest} className={look(kind, small, className)} disabled={disabled || busy} aria-busy={busy || undefined}>
    {busy ? <span className="spinner" aria-hidden="true" /> : icon && <Icon name={icon} size={small ? 16 : 18} />}
    <span>{children}</span>
  </button>
}

export function LinkButton({ href, kind = 'secondary', small = false, icon, children, label }: Look & { href: string; label?: string }) {
  return <a className={look(kind, small)} href={href} aria-label={label}>
    {icon && <Icon name={icon} size={small ? 16 : 18} />}<span>{children}</span>
  </a>
}

// An icon alone always needs a name. The title shows it to pointer users.
export function IconButton({ icon, label, className = '', ...rest }:
  { icon: IconName; label: string } & ButtonHTMLAttributes<HTMLButtonElement>) {
  return <button type="button" title={label} {...rest} className={'icon-button ' + className} aria-label={label}><Icon name={icon} /></button>
}

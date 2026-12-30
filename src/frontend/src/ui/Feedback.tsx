import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { Button, IconButton } from './Button'
import { Icon, type IconName } from './Icon'

type NoticeTone = 'danger' | 'success' | 'info' | 'caution'
const noticeIcons: Record<NoticeTone, IconName> = { danger: 'alert', success: 'check', info: 'info', caution: 'alert' }

export function Notice({ tone = 'danger', children, action }: { tone?: NoticeTone; children: ReactNode; action?: ReactNode }) {
  if (!children) return null
  return <div className={'notice notice-' + tone} role={tone === 'danger' ? 'alert' : 'status'}>
    <Icon name={noticeIcons[tone]} />
    <div className="notice-body">{children}</div>
    {action}
  </div>
}

export function EmptyState({ title, children, action }: { title: string; children?: ReactNode; action?: ReactNode }) {
  return <div className="empty-state">
    <svg className="empty-scale" viewBox="0 0 120 30" aria-hidden="true">
      {Array.from({ length: 21 }, (_, index) => <path key={index}
        d={'M' + (index * 5.5 + 5) + ' 0v' + (index === 10 ? 28 : index % 5 ? 8 : 16)} />)}
    </svg>
    <h2>{title}</h2>
    {children && <p>{children}</p>}
    {action}
  </div>
}

export function LoadError({ message, retry }: { message: string; retry: () => void }) {
  return <div className="load-error" role="alert">
    <Icon name="alert" size={22} />
    <p>{message}</p>
    <Button icon="refresh" onClick={retry}>Try again</Button>
  </div>
}

export function Skeleton({ label, rows = 6 }: { label: string; rows?: number }) {
  return <div className="skeleton" role="status">
    <span className="visually-hidden">Loading {label}…</span>
    {Array.from({ length: rows }, (_, index) => <div key={index} className="skeleton-row" aria-hidden="true">
      <i /><i /><i /><i />
    </div>)}
  </div>
}

interface ToastItem { id: number; message: string; tone: 'success' | 'info' }
const ToastContext = createContext<(message: string, tone?: ToastItem['tone']) => void>(() => {})
export const useToast = () => useContext(ToastContext)
let nextToast = 1

function Toast({ item, dismiss }: { item: ToastItem; dismiss: (id: number) => void }) {
  const [held, setHeld] = useState(false)
  useEffect(() => {
    if (held) return
    const timer = window.setTimeout(() => dismiss(item.id), 7000)
    return () => window.clearTimeout(timer)
  }, [held, item.id, dismiss])
  return <div className={'toast-card toast-' + item.tone} onMouseEnter={() => setHeld(true)} onMouseLeave={() => setHeld(false)}
    onFocus={() => setHeld(true)} onBlur={() => setHeld(false)}>
    <Icon name={item.tone === 'success' ? 'check' : 'info'} />
    <span>{item.message}</span>
    <IconButton icon="close" label="Dismiss" onClick={() => dismiss(item.id)} />
  </div>
}

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([])
  const dismiss = useCallback((id: number) => setItems(list => list.filter(item => item.id !== id)), [])
  const show = useCallback((message: string, tone: ToastItem['tone'] = 'success') =>
    setItems(list => [...list.slice(-2), { id: nextToast++, message, tone }]), [])
  return <ToastContext.Provider value={show}>
    {children}
    <div className="toast-region" role="status" aria-live="polite">
      {items.map(item => <Toast key={item.id} item={item} dismiss={dismiss} />)}
    </div>
  </ToastContext.Provider>
}

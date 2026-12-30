import { useId, useLayoutEffect, useRef, type ReactNode } from 'react'
import { Button, IconButton } from './Button'
import { Notice } from './Feedback'

// The native modal dialog traps focus and makes the page behind it inert.
export function Dialog({ title, children, onClose, kind = 'modal', busy = false }: {
  title: ReactNode
  children: ReactNode
  onClose: () => void
  kind?: 'modal' | 'sheet' | 'drawer'
  busy?: boolean
}) {
  const element = useRef<HTMLDialogElement>(null)
  const open = useRef(false)
  const id = useId()

  useLayoutEffect(() => {
    const dialog = element.current!
    const origin = document.activeElement
    dialog.showModal()
    open.current = true
    return () => {
      // A late close event must not reach the next dialog.
      open.current = false
      dialog.close()
      if (origin instanceof HTMLElement && origin.isConnected) origin.focus()
    }
  }, [])

  return <dialog ref={element} className={'dialog dialog-' + kind} aria-labelledby={id}
    onCancel={event => { event.preventDefault(); if (!busy) onClose() }}
    onClose={() => { if (open.current) onClose() }}
    onMouseDown={event => { if (kind !== 'modal' && event.target === element.current) onClose() }}>
    <div className="dialog-panel">
      {/* The drawer shows the wordmark and its own close button instead. */}
      <header className={kind === 'drawer' ? 'visually-hidden' : 'dialog-head'}>
        <h2 id={id}>{title}</h2>
        {kind === 'sheet' && <IconButton icon="close" label="Close" onClick={onClose} />}
      </header>
      {children}
    </div>
  </dialog>
}

export function ConfirmDialog({ title, children, confirm, cancel = 'Cancel', danger = false, busy = false, error, onConfirm, onCancel }: {
  title: ReactNode
  children?: ReactNode
  confirm: string
  cancel?: string
  danger?: boolean
  busy?: boolean
  error?: string
  onConfirm: () => void
  onCancel: () => void
}) {
  return <Dialog title={title} onClose={onCancel} busy={busy}>
    <form noValidate onSubmit={event => { event.preventDefault(); onConfirm() }}>
      <div className="dialog-body">
        <Notice>{error}</Notice>
        {children}
      </div>
      <footer className="dialog-actions">
        <Button disabled={busy} onClick={onCancel}>{cancel}</Button>
        <Button type="submit" kind={danger ? 'danger' : 'primary'} busy={busy}>{confirm}</Button>
      </footer>
    </form>
  </Dialog>
}

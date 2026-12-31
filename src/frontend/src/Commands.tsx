import { useState, type ReactNode } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Button } from './ui/Button'
import { Notice, useToast } from './ui/Feedback'

export type Draft = Record<string, string>

export interface DialogProps {
  // A new object after every refusal, even when the message is the same.
  attempt: object
  draft: Draft
  busy: boolean
  error?: string
  onCancel: () => void
  onConfirm: (draft: Draft) => void
}

export interface Command<T> {
  item: T
  path: string
  body: (draft: Draft) => object
  saved: string
  dialog: (props: DialogProps) => ReactNode
  // Tells whether nothing was saved. The default compares the versions.
  unsaved?: (latest: T) => boolean
}

interface Attempt<T> { command: Command<T>; draft: Draft; error?: string }
export type Outcome = 'saved' | 'conflict' | 'unknown'
interface Refresh<T> { attempt: Attempt<T>; outcome: Outcome }

// The user can correct these. Every other conflict means that the record changed.
const correctable = ['urn:mms:server-clock', 'urn:mms:technician-unavailable']
// The spare parts changed, not the record. The dialog closes, because it holds the old stock versions.
const stock = ['urn:mms:insufficient-stock', 'urn:mms:stale-part-version']

// Runs one command at a time and always reads the saved record back before allowing another.
// A list starts it with its row. The answer is always the full record.
export function useCommands<T extends { version: number }, Saved extends T = T>({ record, changed, unsaved, resolved, missing, gone, updated }: {
  record: (item: T) => string
  changed: string
  unsaved: (latest: Saved) => string
  resolved: (latest: Saved) => string
  missing?: string
  // Runs when the record is no longer available to this user.
  gone?: () => void
  updated: (latest: Saved, outcome: Outcome) => void
}) {
  const { request } = useAuth()
  const toast = useToast()
  const [attempt, setAttempt] = useState<Attempt<T>>()
  const [busy, setBusy] = useState(false)
  const [pendingRefresh, setPendingRefresh] = useState<Refresh<T>>()
  const [error, setError] = useState('')
  const [refreshError, setRefreshError] = useState('')
  const locked = busy || !!pendingRefresh

  // A reassigned record is gone for its former technician.
  const isMissing = (error: unknown) => !!missing && error instanceof ApiError && error.status === 404

  function leave() {
    setError(missing!)
    gone?.()
  }

  function start(command: Command<T>) {
    if (locked) return
    setError('')
    setAttempt({ command, draft: {} })
  }

  async function run(command: Command<T>, draft: Draft) {
    if (locked) return
    setBusy(true)
    setError('')
    let outcome: Outcome = 'saved'
    try {
      await request<unknown>(command.path, 'POST', command.body(draft))
      toast(command.saved)
    } catch (error) {
      if (error instanceof ApiError && error.status === 409 && !correctable.includes(error.type ?? '')) {
        outcome = 'conflict'
        setError(stock.includes(error.type ?? '') ? error.message : changed)
      } else if (error instanceof ApiError && error.status < 500 && error.status !== 408) {
        // Keep the dialog open for a refusal the user can correct. The typed values stay.
        if ([400, 409, 429].includes(error.status)) setAttempt({ command, draft, error: errorMessage(error) })
        else {
          setAttempt(undefined)
          if (isMissing(error)) leave()
          else setError(errorMessage(error))
        }
        setBusy(false)
        return
      } else {
        outcome = 'unknown'
        setError('The outcome is not confirmed yet.')
      }
    }
    setAttempt(undefined)
    await refresh({ attempt: { command, draft }, outcome })
  }

  async function refresh(next: Refresh<T>) {
    setBusy(true)
    setPendingRefresh(next)
    setRefreshError('')
    const { attempt: { command, draft }, outcome } = next
    try {
      const latest = await request<Saved>(record(command.item))
      setPendingRefresh(undefined)
      if (outcome === 'unknown') {
        setError('')
        // An unchanged record proves that no action was saved when this read ran.
        if (command.unsaved?.(latest) ?? latest.version === command.item.version)
          setAttempt({ command, draft, error: 'This action was not saved. ' + unsaved(latest) + ' Try again or cancel.' })
        else toast(resolved(latest), 'info')
      }
      updated(latest, outcome)
    } catch (error) {
      if (isMissing(error)) {
        setPendingRefresh(undefined)
        leave()
      } else setRefreshError('Refresh failed. Check the saved record before continuing. ' + errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return {
    start, locked,
    feedback: <>
      <Notice>{error}</Notice>
      {pendingRefresh && refreshError && <Notice action={<Button small icon="refresh" busy={busy} onClick={() => refresh(pendingRefresh)}>Retry refresh</Button>}>
        {refreshError}
      </Notice>}
      {attempt?.command.dialog({ attempt, draft: attempt.draft, error: attempt.error, busy,
        onCancel: () => setAttempt(undefined), onConfirm: draft => run(attempt.command, draft) })}
    </>,
  }
}

import { useState } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Button } from './ui/Button'
import { Notice } from './ui/Feedback'
import { UserText } from './ui/Format'

export const isStale = (error: unknown) => error instanceof ApiError && error.type === 'urn:mms:stale-version'

export type Difference = [label: string, saved: string, draft: string]

// Someone saved first. Show what differs, then let the user choose. Nothing is overwritten silently.
export function Conflict<T extends { version: number }>({ path, compare, keepDraft, useSaved }: {
  path: string
  compare: (latest: T) => Difference[]
  keepDraft: (latest: T) => void
  useSaved: (latest: T) => void
}) {
  const { request } = useAuth()
  const [latest, setLatest] = useState<T>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function load() {
    setBusy(true)
    setError('')
    try {
      setLatest(await request<T>(path))
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  const differences = latest && compare(latest).filter(([, saved, draft]) => saved !== draft)
  return <Notice tone="caution">
    <strong>This record changed after you opened it.</strong>
    <div>Your draft is safe. Compare it with the saved values before you save again.</div>
    {error && <div role="alert">{error}</div>}
    {!latest || !differences ? <div className="conflict-actions">
      <Button small icon="refresh" busy={busy} onClick={load}>Compare with saved values</Button>
    </div> : <>
      {differences.length ? <table className="compare">
        <thead><tr><th scope="col">Field</th><th scope="col">Saved value</th><th scope="col">Your draft</th></tr></thead>
        <tbody>{differences.map(([label, saved, draft]) => <tr key={label}>
          <th scope="row">{label}</th>
          <td data-label="Saved value"><UserText>{saved}</UserText></td>
          <td data-label="Your draft"><UserText>{draft}</UserText></td>
        </tr>)}</tbody>
      </table> : <div>Your draft matches the saved values.</div>}
      <div className="conflict-actions">
        <Button small kind="primary" onClick={() => keepDraft(latest)}>Keep my draft</Button>
        <Button small onClick={() => useSaved(latest)}>Use saved values</Button>
      </div>
    </>}
  </Notice>
}

// Saves, then reads the record back. The version shows whether the server changed anything.
export async function saveRecord<T extends { version: number }>(request: ReturnType<typeof useAuth>['request'],
  path: string, version: number, changes: object) {
  await request<void>(path, 'PUT', { ...changes, expectedVersion: version })
  try {
    const record = await request<T>(path)
    return { record, unchanged: record.version === version }
  } catch {
    // The save succeeded. Only the confirmation read failed.
    return { record: undefined, unchanged: false }
  }
}

import { useCallback, useState, type ReactNode } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Notice } from './Shared'

export function useVersion<T extends { version: number }>(initial?: T) {
  const [record, setRecord] = useState(initial)
  const [stale, setStale] = useState(false)

  function handleError(error: unknown) {
    if (error instanceof ApiError && error.type === 'urn:mms:stale-version') setStale(true)
    return errorMessage(error)
  }

  const accept = useCallback((latest?: T) => {
    setRecord(latest)
    setStale(false)
  }, [])

  return { record, stale, handleError, accept }
}

export function Conflict<T extends { version: number }>({ path, show, accept }: {
  path: string
  show: (record: T) => ReactNode
  accept: (record: T) => void
}) {
  const { request } = useAuth()
  const [latest, setLatest] = useState<T>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function refresh() {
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

  return <div className="border rounded p-3 mb-3 text-break">
    <Notice message={error} />
    {latest ? <>
      <h2 className="h5">Latest saved values</h2>
      {show(latest)}
      <button type="button" className="btn btn-outline-primary" onClick={() => accept(latest)}>
        Keep my draft and use this version
      </button>
    </> : <button type="button" className="btn btn-primary" disabled={busy} onClick={refresh}>
      {busy ? 'Refreshing…' : 'Refresh saved values'}
    </button>}
  </div>
}

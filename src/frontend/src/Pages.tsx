import { useEffect, useState } from 'react'
import { errorMessage } from './api'
import { useAuth } from './Auth'
import { Notice } from './Shared'

interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  hasNext: boolean
}

export function usePage<T>(path: string) {
  const { request } = useAuth()
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<Page<T>>()
  const [error, setError] = useState('')
  const [revision, setRevision] = useState(0)

  function load(number = page) {
    setPage(number)
    setError('')
    setResult(undefined)
    setRevision(value => value + 1)
  }

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    request<Page<T>>(path + (path.includes('?') ? '&' : '?') + 'page=' + page, 'GET', undefined, signal)
      .then(data => { if (!signal.aborted) setResult(data) })
      .catch(error => { if (!signal.aborted) setError(errorMessage(error)) })
    return () => controller.abort()
  }, [path, page, request, revision])

  function replace(match: (item: T) => boolean, updated: T) {
    setResult(data => data && { ...data, items: data.items.map(item => match(item) ? updated : item) })
  }

  return { items: result?.items, page, hasNext: result?.hasNext, error, load, replace }
}

export function PageButtons({ page, hasNext, load, disabled }: {
  page: number
  hasNext?: boolean
  load: (page: number) => void
  disabled?: boolean
}) {
  if (page === 1 && !hasNext) return null
  return <div className="d-flex flex-wrap gap-2 align-items-center my-3">
    <button type="button" className="btn btn-outline-secondary" disabled={disabled || page === 1}
      onClick={() => load(page - 1)}>Previous</button>
    <span>Page {page}</span>
    <button type="button" className="btn btn-outline-secondary" disabled={disabled || !hasNext}
      onClick={() => load(page + 1)}>Next</button>
  </div>
}

export function PageLoading({ error, retry, label }: { error: string; retry: () => void; label: string }) {
  return error ? <>
    <Notice message={error} />
    <button type="button" className="btn btn-primary" onClick={() => retry()}>Retry</button>
  </> : <p role="status">Loading {label}…</p>
}

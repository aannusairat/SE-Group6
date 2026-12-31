import { useCallback, useEffect, useRef, useState, type ReactNode, type RefObject } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import type { Outcome } from './Commands'
import { LinkButton } from './ui/Button'
import { backText, PageHeader, showRefusal, type Back } from './ui/Data'
import { EmptyState, LoadError, Skeleton } from './ui/Feedback'

interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

// Reads one page. Earlier rows stay visible while the next ones load.
export function usePage<T>(path: string, params: { page: number; pageSize: number } & Record<string, string | number>,
  onPage: (page: number, replace?: boolean) => void) {
  const { request } = useAuth()
  const [state, setState] = useState<{ query: string; result?: Page<T>; error: string }>({ query: '', error: '' })
  const [revision, setRevision] = useState(0)
  const query = path + '?' + new URLSearchParams(
    Object.entries(params).filter(([, value]) => value !== '').map(([name, value]) => [name, String(value)]))
  const key = query + '#' + revision

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    request<Page<T>>(query, 'GET', undefined, signal)
      .then(result => {
        if (signal.aborted) return
        // The last page can empty when records change. Move to the new last page.
        if (!result.items.length && result.totalCount && result.page > 1)
          onPage(Math.ceil(result.totalCount / result.pageSize), true)
        else setState({ query: key, result, error: '' })
      })
      .catch(error => { if (!signal.aborted) setState({ query: key, error: errorMessage(error) }) })
    return () => controller.abort()
  }, [key, request])

  const reload = useCallback(() => setRevision(value => value + 1), [])
  return { items: state.result?.items, total: state.result?.totalCount ?? 0,
    first: state.result ? (state.result.page - 1) * state.result.pageSize + 1 : 1, error: state.error, busy: state.query !== key, reload }
}

// A missing ID reads a single record, such as the facility.
export function useRecord<T>(section: string, id?: string) {
  const path = id === undefined ? section : section + '/' + id
  const valid = id === undefined || /^[1-9]\d{0,9}$/.test(id)
  const { request } = useAuth()
  const [state, setState] = useState<{ record?: T; error?: string; missing?: boolean }>({})
  const [revision, setRevision] = useState(0)

  useEffect(() => {
    if (!valid) return setState({ missing: true })
    const controller = new AbortController()
    request<T>(path, 'GET', undefined, controller.signal)
      .then(record => { if (!controller.signal.aborted) setState({ record }) })
      .catch(error => {
        if (!controller.signal.aborted)
          setState({ error: errorMessage(error), missing: error instanceof ApiError && error.status === 404 })
      })
    return () => controller.abort()
  }, [path, request, revision])

  const reload = useCallback(() => { setState({}); setRevision(value => value + 1) }, [])
  const setRecord = useCallback((record: T) => setState({ record }), [])
  return { ...state, reload, setRecord }
}

// Counts refresh quietly. Old values stay until the new ones arrive.
export function useCounts<T>(path: string) {
  const { request } = useAuth()
  const [state, setState] = useState<{ counts?: T; error: string }>({ error: '' })
  const [revision, setRevision] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    request<T>(path, 'GET', undefined, controller.signal)
      .then(counts => { if (!controller.signal.aborted) setState({ counts, error: '' }) })
      .catch(error => { if (!controller.signal.aborted) setState({ error: errorMessage(error) }) })
    return () => controller.abort()
  }, [path, request, revision])

  const reload = useCallback(() => setRevision(value => value + 1), [])
  return { ...state, reload }
}

// Shared loading, failure and missing states for pages that show one record.
export function RecordPage<T>({ source, title, name, back, children }: {
  source: { record?: T; error?: string; missing?: boolean; reload: () => void }
  title: string
  name: string
  back?: Back
  children: (record: T) => ReactNode
}) {
  if (source.record) return children(source.record)
  return <>
    {/* The empty state has its own way back. */}
    <PageHeader title={title} back={source.missing ? undefined : back} />
    <div className="list">
      {source.missing ? <EmptyState title={'This ' + name + ' does not exist'}
        action={back && <LinkButton href={back.href} icon="left">{backText(back)}</LinkButton>}>
        The link may be old, or the record is not available to you.
      </EmptyState> : source.error ? <LoadError message={source.error} retry={source.reload} />
        : <Skeleton label={name} />}
    </div>
  </>
}

// Follows an action in a row. The rows and totals load again, and the row may leave the filtered list, so the list takes the focus.
export function useRowAction(...reload: (() => void)[]) {
  const list = useRef<HTMLElement>(null)
  function done(outcome: Outcome) {
    for (const run of reload) run()
    // A late answer must not move a user who has left the list.
    if (!list.current) return
    if (outcome === 'conflict') showRefusal()
    else list.current.focus()
  }
  return { list, done }
}

// Keeps the focus in the list when the focused control disappears, such as Clear filters.
export function ListPanel({ label, children, ref }: { label: string; children: ReactNode; ref?: RefObject<HTMLElement | null> }) {
  const own = useRef<HTMLElement>(null)
  const element = ref ?? own
  const inside = useRef(false)
  useEffect(() => {
    // React reports no focus event when a closing dialog returns the focus, so check after each render.
    if (element.current?.contains(document.activeElement)) inside.current = true
    else if (inside.current && document.activeElement === document.body) element.current?.focus({ preventScroll: true })
  })
  return <section className="list" aria-label={label} tabIndex={-1} ref={element}
    onFocus={() => { inside.current = true }}
    onBlur={event => { inside.current = event.currentTarget.contains(event.relatedTarget) }}>
    {children}
  </section>
}

// One list surface: loading, failure, empty and filled states in the same place.
export function ListBody({ label, page, empty, children }: {
  label: string
  page: { items?: unknown[]; total: number; first: number; busy: boolean; error: string; reload: () => void }
  empty: ReactNode
  children: ReactNode
}) {
  if (page.error) return <LoadError message={page.error} retry={page.reload} />
  if (!page.items) return <Skeleton label={label} rows={8} />
  const { items, total, first } = page
  return <>
    <p className="visually-hidden" role="status">
      {!items.length ? 'No ' + label + ' found.' : total ? 'Showing ' + first + ' to ' + Math.min(first + items.length - 1, total) + ' of ' + total + ' ' + label + '.' : ''}
    </p>
    {items.length ? children : empty}
  </>
}

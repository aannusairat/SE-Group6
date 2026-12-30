import { createContext, useCallback, useContext, useEffect, useId, useMemo, useRef, useState, type ReactNode } from 'react'
import { ConfirmDialog } from './ui/Dialog'

interface Router {
  path: string[]
  query: URLSearchParams
  // False until the first navigation, so the initial load keeps the browser's own focus.
  moved: boolean
  navigate: (to: string, options?: { replace?: boolean; saved?: boolean }) => void
  // Runs the action at once, or after the user agrees to lose unsaved changes.
  leave: (action: () => void) => void
  setDirty: (id: string, dirty: boolean) => void
  listHref: (section: string) => string
}

const RouterContext = createContext<Router | null>(null)

export function useRouter() {
  const router = useContext(RouterContext)
  if (!router) throw new Error('Missing router')
  return router
}

const readHash = () => location.hash.replace(/^#\/?/, '')

export function RouterProvider({ home, children }: { home: string; children: ReactNode }) {
  const [current, setCurrent] = useState(() => readHash() || home)
  const [moved, setMoved] = useState(false)
  const [pending, setPending] = useState<{ run: () => void }>()
  const shown = useRef(current)
  const dirty = useRef(new Set<string>())
  const lists = useRef(new Map<string, string>())

  const show = useCallback((to: string) => {
    if (to.split('?')[0] !== shown.current.split('?')[0]) window.scrollTo(0, 0)
    shown.current = to
    setMoved(true)
    setCurrent(to)
  }, [])

  const leave = useCallback((action: () => void) => {
    if (dirty.current.size) setPending({ run: action })
    else action()
  }, [])

  const navigate = useCallback<Router['navigate']>((to, { replace = false, saved = false } = {}) => {
    const next = to.replace(/^#\/?/, '')
    if (saved) {
      dirty.current.clear()
      setPending(undefined)
    }
    if (next === shown.current) return
    const go = () => {
      if (replace) history.replaceState(null, '', '#' + next)
      else history.pushState(null, '', '#' + next)
      show(next)
    }
    // A change to the query of the same page keeps its forms mounted.
    if (next.split('?')[0] === shown.current.split('?')[0]) go()
    else leave(go)
  }, [leave, show])

  useEffect(() => {
    function changed() {
      const next = readHash() || home
      if (next === shown.current) return
      if (!dirty.current.size) return show(next)
      // Back and Forward have already moved. Restore the address, then ask.
      history.pushState(null, '', '#' + shown.current)
      navigate(next)
    }
    function click(event: MouseEvent) {
      if (event.defaultPrevented || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return
      const link = (event.target as Element).closest?.('a[href^="#"]')
      if (!link || link.hasAttribute('data-skip')) return
      event.preventDefault()
      navigate(link.getAttribute('href')!)
    }
    function unload(event: BeforeUnloadEvent) {
      if (dirty.current.size) event.preventDefault()
    }
    window.addEventListener('popstate', changed)
    window.addEventListener('hashchange', changed)
    window.addEventListener('beforeunload', unload)
    document.addEventListener('click', click)
    return () => {
      window.removeEventListener('popstate', changed)
      window.removeEventListener('hashchange', changed)
      window.removeEventListener('beforeunload', unload)
      document.removeEventListener('click', click)
    }
  }, [home, navigate, show])

  const setDirty = useCallback((id: string, value: boolean) => {
    if (value) dirty.current.add(id)
    else dirty.current.delete(id)
  }, [])

  const listHref = useCallback((section: string) => '#' + (lists.current.get(section) ?? section), [])

  const router = useMemo(() => {
    const [route, query = ''] = current.split('?')
    const path = route.split('/').filter(Boolean)
    // Remember the page and filters of each list for the way back from a record.
    if (path.length === 1) lists.current.set(path[0], current)
    return { path, query: new URLSearchParams(query), moved, navigate, leave, setDirty, listHref }
  }, [current, moved, navigate, leave, setDirty, listHref])

  return <RouterContext.Provider value={router}>
    {children}
    {pending && <ConfirmDialog title="Discard unsaved changes?" confirm="Discard changes" cancel="Keep editing" danger
      onCancel={() => setPending(undefined)}
      onConfirm={() => { setPending(undefined); pending.run() }}>
      <p>Your edits on this page have not been saved.</p>
    </ConfirmDialog>}
  </RouterContext.Provider>
}

export function useUnsaved(dirty: boolean) {
  const { setDirty } = useRouter()
  const id = useId()
  useEffect(() => {
    setDirty(id, dirty)
    return () => setDirty(id, false)
  }, [id, dirty, setDirty])
}

// A save can finish after the user has left. Its form must not move the page then.
export function useMounted() {
  const mounted = useRef(false)
  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])
  return mounted
}

export const pageSizes = [10, 25, 50]

// List page, size and filters live in the address, so Back, reload and shared links keep them.
export function useListState() {
  const { path, query, navigate } = useRouter()
  const requested = Number(query.get('page'))
  const page = Number.isInteger(requested) && requested > 0 && requested <= 1000000 ? requested : 1
  const size = Number(query.get('size'))
  const pageSize = pageSizes.includes(size) ? size : pageSizes[0]

  function change(values: Record<string, string>, replace = true) {
    const next = new URLSearchParams(query)
    next.delete('page')
    for (const [name, value] of Object.entries(values)) {
      if (value) next.set(name, value)
      else next.delete(name)
    }
    navigate(path.join('/') + (next.size ? '?' + next : ''), { replace })
  }

  return {
    page, pageSize, change,
    get: (name: string) => query.get(name) ?? '',
    setPage: (number: number, replace = false) => change({ page: number > 1 ? String(number) : '' }, replace),
    setPageSize: (number: number) => change({ size: number === pageSizes[0] ? '' : String(number) }),
    clear: (...names: string[]) => change(Object.fromEntries(names.map(name => [name, '']))),
  }
}

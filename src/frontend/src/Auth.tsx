import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode, type RefObject } from 'react'
import { api, ApiError, errorMessage, type User } from './api'
import { Button } from './ui/Button'
import { Notice } from './ui/Feedback'
import { Wordmark } from './ui/Icon'

interface FormDraft { userId: number; key: string; values: Record<string, string> }

interface AuthState {
  user: User | null
  notice: { text: string; success?: boolean }
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  // Reads the account again. The message replaces the standard text if the session has ended.
  refresh: (ended?: string) => Promise<void>
  passwordChanged: () => void
  request: typeof api
  // The changed form on screen, and the one that an expired session removed. Both stay in memory only.
  openDraft: RefObject<FormDraft | undefined>
  keptDraft: RefObject<FormDraft | undefined>
}

const AuthContext = createContext<AuthState | null>(null)

export function useAuth() {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('Missing authentication provider')
  return auth
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [notice, setNotice] = useState<AuthState['notice']>({ text: '' })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const openDraft = useRef<FormDraft>(undefined)
  const keptDraft = useRef<FormDraft>(undefined)

  const refresh = useCallback(async (ended?: string) => {
    setError('')
    try {
      const found = await api<User>('auth/me')
      // Another person must never receive the draft.
      if (keptDraft.current?.userId !== found.userId) keptDraft.current = undefined
      setUser(found)
    } catch (error) {
      setUser(null)
      if (error instanceof ApiError && error.status === 401) {
        if (ended !== '') setNotice({ text: ended ?? error.message })
      } else {
        setError(errorMessage(error))
      }
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => { void refresh('') }, [refresh])

  const request: typeof api = useCallback(async (path, method, body, signal) => {
    try {
      return await api(path, method, body, signal)
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        // A second refused call must not clear the draft that the first one kept.
        keptDraft.current = openDraft.current ?? keptDraft.current
        setUser(null)
        setNotice({ text: error.message })
      }
      throw error
    }
  }, [])

  async function signIn(email: string, password: string) {
    setNotice({ text: '' })
    await api<void>('auth/login', 'POST', { email, password })
    await refresh()
  }

  function passwordChanged() {
    setUser(null)
    setNotice({ text: 'Password changed. Sign in again with your new password.', success: true })
  }

  async function signOut() {
    await request<void>('auth/logout', 'POST')
    keptDraft.current = undefined
    setUser(null)
    setNotice({ text: 'You have signed out.', success: true })
  }

  if (loading) return <main className="boot" role="status"><Wordmark />Checking your session…</main>
  if (error) return <main className="boot">
    <Wordmark />
    <Notice>{error}</Notice>
    <Button kind="primary" icon="refresh" onClick={() => refresh('')}>Try again</Button>
  </main>
  return <AuthContext.Provider value={{ user, notice, signIn, signOut, refresh, request, passwordChanged, openDraft, keptDraft }}>
    {children}
  </AuthContext.Provider>
}

// Returns the entries that an expired session removed from this form, for the same user only.
export function useKeptDraft(key: string) {
  const { user, keptDraft } = useAuth()
  const [kept] = useState(() => {
    const draft = keptDraft.current
    return draft?.key === key && draft.userId === user?.userId ? draft.values : undefined
  })
  useEffect(() => { if (kept) keptDraft.current = undefined }, [kept, keptDraft])
  return kept
}

// Offers the current entries for keeping while the form is on screen and has changes.
export function useKeepDraft(key: string, values: Record<string, string>, dirty: boolean) {
  const { user, openDraft } = useAuth()
  const userId = user?.userId
  useEffect(() => {
    if (!dirty || !userId) return
    openDraft.current = { userId, key, values }
    return () => { openDraft.current = undefined }
  }, [key, values, dirty, userId, openDraft])
}

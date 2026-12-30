import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { api, ApiError, errorMessage, type User } from './api'
import { Button } from './ui/Button'
import { Notice } from './ui/Feedback'
import { Wordmark } from './ui/Icon'

interface AuthState {
  user: User | null
  notice: { text: string; success?: boolean }
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  // Reads the account again. The message replaces the standard text if the session has ended.
  refresh: (ended?: string) => Promise<void>
  passwordChanged: () => void
  request: typeof api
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

  const refresh = useCallback(async (ended?: string) => {
    setError('')
    try {
      setUser(await api<User>('auth/me'))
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
    setUser(null)
    setNotice({ text: 'You have signed out.', success: true })
  }

  if (loading) return <main className="boot" role="status"><Wordmark />Checking your session…</main>
  if (error) return <main className="boot">
    <Wordmark />
    <Notice>{error}</Notice>
    <Button kind="primary" icon="refresh" onClick={() => refresh('')}>Try again</Button>
  </main>
  return <AuthContext.Provider value={{ user, notice, signIn, signOut, refresh, request, passwordChanged }}>
    {children}
  </AuthContext.Provider>
}

import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { api, ApiError, errorMessage, type User } from './api'
import { Notice } from './Shared'

interface AuthState {
  user: User | null
  notice: string
  signIn: (email: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  refresh: () => Promise<void>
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
  const [notice, setNotice] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const refresh = useCallback(async (showExpired = true) => {
    setError('')
    try {
      setUser(await api<User>('auth/me'))
    } catch (error) {
      setUser(null)
      if (error instanceof ApiError && error.status === 401) {
        if (showExpired) setNotice(error.message)
      } else {
        setError(errorMessage(error))
      }
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => { void refresh(false) }, [refresh])

  const request: typeof api = useCallback(async (path, method, body, signal) => {
    try {
      return await api(path, method, body, signal)
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        setUser(null)
        setNotice(error.message)
      }
      throw error
    }
  }, [])

  async function signIn(email: string, password: string) {
    setNotice('')
    await api<void>('auth/login', 'POST', { email, password })
    await refresh()
  }

  function passwordChanged() {
    setUser(null)
    setNotice('Password changed. Sign in again with your new password.')
  }

  async function signOut() {
    await request<void>('auth/logout', 'POST')
    setUser(null)
    setNotice('You have signed out.')
  }

  if (loading) return <main className="centered" role="status">Checking your session…</main>
  if (error) return <main className="centered">
    <Notice message={error} />
    <button className="btn btn-primary" onClick={() => refresh(false)}>Retry</button>
  </main>
  return <AuthContext.Provider value={{ user, notice, signIn, signOut, refresh, request, passwordChanged }}>
    {children}
  </AuthContext.Provider>
}

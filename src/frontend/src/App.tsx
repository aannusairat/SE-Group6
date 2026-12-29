import { useEffect, useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { AuthProvider, useAuth } from './Auth'
import { EmailField, Notice, PasswordField } from './Shared'
import { Users } from './Users'

function Login() {
  const { signIn, notice } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      await signIn(String(fields.get('email')), String(fields.get('password')))
    } catch (error) {
      setError(error instanceof ApiError && error.status === 401
        ? 'Invalid email or password.' : errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return <main className="centered">
    <section className="login-panel bg-white shadow-sm border rounded-4">
      <div className="text-center mb-4">
        <div className="brand">MMS</div>
        Maintenance Management System
      </div>
      <h1 className="h3 fw-bold mb-4">Sign in</h1>
      <Notice message={error || notice} success={!error && notice === 'You have signed out.'} />
      <form onSubmit={submit}>
        <fieldset disabled={busy}>
          <EmailField login />
          <PasswordField login />
          <button className="btn btn-primary w-100" type="submit">{busy ? 'Signing in…' : 'Sign in'}</button>
        </fieldset>
      </form>
      <a className="d-block mt-4 text-center" href="/status">System status</a>
    </section>
  </main>
}

function Layout() {
  const { user, signOut } = useAuth()
  const [page, setPage] = useState(location.hash)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    function navigate() { setPage(location.hash) }
    window.addEventListener('hashchange', navigate)
    return () => window.removeEventListener('hashchange', navigate)
  }, [])

  async function logout() {
    setBusy(true)
    setError('')
    try {
      await signOut()
      history.replaceState(null, '', '/')
      setPage('')
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  if (!user) return <Login />
  const admin = user.role === 'Administrator'
  const users = page === '#users' || (!page && admin)

  return <div className="workspace">
    <aside>
      <div className="brand">MMS</div>
      <nav aria-label="Main">
        <a href="#account" aria-current={!users ? 'page' : undefined}>My account</a>
        {admin && <a href="#users" aria-current={users ? 'page' : undefined}>Users</a>}
      </nav>
      <button type="button" className="btn sign-out" onClick={logout} disabled={busy}>
        {busy ? 'Signing out…' : 'Sign out'}
      </button>
    </aside>
    <main>
      <Notice message={error} />
      {users ? (admin ? <Users /> : <Notice message="You do not have access to this page." />) :
        <>
          <h1>My account</h1>
          <dl className="account border rounded-3 p-4">
            <dt>Full name</dt><dd>{user.fullName}</dd>
            <dt>Email</dt><dd>{user.email}</dd>
            <dt>Role</dt><dd className="mb-0">{user.role}</dd>
          </dl>
        </>}
    </main>
  </div>
}

export function App() {
  if (location.protocol !== 'https:') return <main className="centered">
    <Notice message="Sign in requires HTTPS." />
    <a href="/status">System status</a>
  </main>
  return <AuthProvider><Layout /></AuthProvider>
}

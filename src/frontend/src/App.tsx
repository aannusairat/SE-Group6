import { useEffect, useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { AuthProvider, useAuth } from './Auth'
import { EmailField, Notice, PasswordField } from './Shared'
import { Users } from './Users'
import { Account } from './Account'
import { Facility } from './Facility'
import { Equipment } from './Equipment'
import { Requests } from './Requests'
import { Activity } from './Activity'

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
      <Notice message={error || notice} success={!error && (notice === 'You have signed out.' || notice.startsWith('Password changed.'))} />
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
  const activePage = page || (admin ? '#users' : '#account')
  const restricted = ['#users', '#facility', '#activity'].includes(activePage)
  const denied = restricted ? !admin : activePage === '#requests' && admin

  return <div className="workspace">
    <aside>
      <div className="brand">MMS</div>
      <nav aria-label="Main">
        <a href="#account" aria-current={activePage === '#account' ? 'page' : undefined}>My account</a>
        {admin && <a href="#users" aria-current={activePage === '#users' ? 'page' : undefined}>Users</a>}
        {admin && <a href="#facility" aria-current={activePage === '#facility' ? 'page' : undefined}>Facility</a>}
        <a href="#equipment" aria-current={activePage === '#equipment' ? 'page' : undefined}>Equipment</a>
        {admin && <a href="#activity" aria-current={activePage === '#activity' ? 'page' : undefined}>Activity log</a>}
        {!admin && <a href="#requests" aria-current={activePage === '#requests' ? 'page' : undefined}>Requests</a>}
      </nav>
      <button type="button" className="btn sign-out" onClick={logout} disabled={busy}>
        {busy ? 'Signing out…' : 'Sign out'}
      </button>
    </aside>
    <main>
      <Notice message={error} />
      {denied ? <Notice message="You do not have access to this page." /> :
        activePage === '#requests' ? <Requests technician={user.role === 'Technician'} /> :
        activePage === '#users' ? <Users /> :
        activePage === '#facility' ? <Facility /> :
        activePage === '#activity' ? <Activity /> :
        activePage === '#equipment' ? <Equipment /> :
        <Account user={user} />}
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

import { useEffect, useRef, useState, type FormEvent } from 'react'
import { errorMessage, roles, type User } from './api'
import { useAuth } from './Auth'
import { EmailField, Notice, PasswordField } from './Shared'

function AccountForm({ user, onClose }: { user?: User; onClose: (message: string) => void }) {
  const { request, refresh, user: current } = useAuth()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [confirm, setConfirm] = useState(false)
  const name = useRef<HTMLInputElement>(null)

  useEffect(() => { name.current?.focus() }, [])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const fullName = String(fields.get('fullName')).trim()
    const password = String(fields.get('password'))
    if (!fullName || (password && !password.trim())) {
      setError('Enter a name and a valid password.')
      return
    }
    const changes = {
      fullName, email: fields.get('email'), role: fields.get('role'), password: password || undefined,
    }
    setBusy(true)
    setError('')
    try {
      if (user) await request<void>('users/' + user.userId, 'PUT', changes)
      else await request<void>('users', 'POST', changes)
      if (user?.userId === current?.userId) await refresh()
      onClose(user ? 'User updated.' : 'User created.')
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  async function deactivate() {
    setBusy(true)
    setError('')
    try {
      await request<void>('users/' + user!.userId + '/deactivate', 'POST')
      if (user?.userId === current?.userId) await refresh()
      onClose('User deactivated.')
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return <section className="editor">
    <h1>{user ? 'Edit user' : 'Add user'}</h1>
    <div className="border p-4 rounded-3">
      <Notice message={error} />
      {confirm ? <>
        <h2 className="h5">Deactivate {user?.fullName}?</h2>
        <p>{user?.userId === current?.userId
          ? 'Deactivation signs you out. Another active administrator must remain.'
          : 'This user will lose access immediately.'}</p>
        <button className="btn btn-danger me-2" disabled={busy} onClick={deactivate}>
          {busy ? 'Deactivating…' : 'Deactivate user'}
        </button>
        <button className="btn btn-outline-secondary" disabled={busy} onClick={() => setConfirm(false)}>Cancel</button>
      </> : <form onSubmit={save}>
        <fieldset disabled={busy}>
          <label className="form-label" htmlFor="fullName">Full name</label>
          <input ref={name} className="form-control mb-3" id="fullName" name="fullName"
            required maxLength={100} defaultValue={user?.fullName} />
          <EmailField email={user?.email} />
          <label className="form-label" htmlFor="role">Role</label>
          <select className="form-select mb-3" id="role" name="role" defaultValue={user?.role ?? 'Technician'}>
            {roles.map(role => <option key={role}>{role}</option>)}
          </select>
          <PasswordField editing={!!user} />
          {user?.userId === current?.userId && <p className="form-text">
            Changing your role or password signs you out. Another active administrator must remain before you change roles.
          </p>}
          <div className="d-flex gap-2 flex-wrap">
            <button className="btn btn-primary" type="submit">{busy ? 'Saving…' : 'Save user'}</button>
            <button className="btn btn-outline-secondary" type="button" onClick={() => onClose('')}>Cancel</button>
            {user?.isActive && <button className="btn btn-outline-danger ms-md-auto" type="button"
              onClick={() => { setConfirm(true); setError('') }}>Deactivate</button>}
          </div>
        </fieldset>
      </form>}
    </div>
  </section>
}

export function Users() {
  const { request } = useAuth()
  const [users, setUsers] = useState<User[]>([])
  const [editing, setEditing] = useState<User | null>()
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [loading, setLoading] = useState(true)
  const heading = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    if (!loading) return
    const controller = new AbortController()
    request<User[]>('users', 'GET', undefined, controller.signal)
      .then(setUsers)
      .catch(error => { if (!controller.signal.aborted) setError(errorMessage(error)) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [loading, request])

  function close(message: string) {
    setEditing(undefined)
    setSuccess(message)
    setLoading(true)
  }

  useEffect(() => {
    if (editing === undefined) heading.current?.focus()
  }, [editing])

  if (editing !== undefined) return <AccountForm user={editing ?? undefined} onClose={close} />

  return <>
    <div className="d-flex justify-content-between align-items-center mb-4">
      <h1 ref={heading} tabIndex={-1} className="mb-0">Users</h1>
      <button className="btn btn-primary" disabled={loading || !!error} onClick={() => setEditing(null)}>
        <span aria-hidden="true">+ </span>Add user
      </button>
    </div>
    <Notice message={success} success />
    <Notice message={error} />
    {loading ? <p role="status">Loading users…</p> : error ?
      <button className="btn btn-primary" onClick={() => { setError(''); setLoading(true) }}>Retry</button> :
      <div className="border rounded-3 overflow-hidden">
        <table className="table align-middle mb-0">
          <thead><tr><th>Name</th><th>Role</th><th>Status</th><th><span className="visually-hidden">Actions</span></th></tr></thead>
          <tbody>{users.map(user => <tr key={user.userId}>
            <td><strong>{user.fullName}</strong><small className="d-block text-secondary">{user.email}</small></td>
            <td>{user.role}</td>
            <td><span className={user.isActive ? 'active-dot' : 'inactive-dot'} />{user.isActive ? 'Active' : 'Inactive'}</td>
            <td className="text-end"><button className="btn btn-outline-secondary btn-sm"
              aria-label={'Edit ' + user.fullName} onClick={() => setEditing(user)}>Edit</button></td>
          </tr>)}</tbody>
        </table>
      </div>}
  </>
}

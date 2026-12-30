import { useEffect, useRef, useState, type FormEvent } from 'react'
import { roles, type User } from './api'
import { PageButtons, PageLoading, usePage } from './Pages'
import { Conflict, useVersion } from './Conflict'
import { useAuth } from './Auth'
import { EmailField, Notice, PasswordField, ProfileField, LocalTime } from './Shared'

export function AccountDetails({ user }: { user: User }) {
  return <dl className="account text-break">
    <dt>Full name</dt><dd>{user.fullName}</dd>
    <dt>Email</dt><dd>{user.email}</dd>
    <dt>Role</dt><dd>{user.role}</dd>
    <dt>Status</dt><dd>{user.isActive ? 'Active' : 'Inactive'}</dd>
    <dt>Phone number</dt><dd>{user.phoneNumber || '—'}</dd>
    <dt>Specialization</dt><dd>{user.specialization || '—'}</dd>
    <dt>Created</dt><dd><LocalTime value={user.createdAt} /></dd>
    <dt>Last login</dt><dd><LocalTime value={user.lastLoginAt} /></dd>
  </dl>
}

function AccountForm({ user: initial, onClose }: { user?: User; onClose: (message: string) => void }) {
  const { request, refresh, user: current } = useAuth()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const { record: user, stale, handleError, accept } = useVersion(initial)
  const [confirm, setConfirm] = useState(false)
  const own = user?.userId === current?.userId
  const action = user?.isActive ? 'Deactivate' : 'Reactivate'
  const name = useRef<HTMLInputElement>(null)

  useEffect(() => { name.current?.focus() }, [])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const fullName = String(fields.get('fullName')).trim()
    const password = String(fields.get('password') ?? '')
    if (!fullName || (password && !password.trim())) {
      setError('Enter a name and a valid password.')
      return
    }
    const changes = {
      fullName, email: fields.get('email'), role: fields.get('role'), password: password || undefined,
      phoneNumber: fields.get('phoneNumber'), specialization: fields.get('specialization'),
    }
    setBusy(true)
    setError('')
    try {
      if (user) await request<void>('users/' + user.userId, 'PUT', { ...changes, expectedVersion: user.version })
      else await request<void>('users', 'POST', changes)
      if (own) await refresh()
      onClose(user ? 'User updated.' : 'User created.')
    } catch (error) {
      setConfirm(false)
      setError(handleError(error))
    } finally {
      setBusy(false)
    }
  }

  async function changeState() {
    setBusy(true)
    setError('')
    try {
      await request<void>('users/' + user!.userId + '/' + action.toLowerCase(), 'POST', { expectedVersion: user!.version })
      if (own) await refresh()
      onClose(user!.isActive ? 'User deactivated.' : 'User reactivated. A fresh login is required.')
    } catch (error) {
      setConfirm(false)
      setError(handleError(error))
    } finally {
      setBusy(false)
    }
  }

  return <section className="editor">
    <h1>{user ? 'Edit user' : 'Add user'}</h1>
    <div className="border p-4 rounded-3">
      <Notice message={error} />
      {stale && <Conflict<User> path={'users/' + user!.userId}
        show={latest => <AccountDetails user={latest} />}
        accept={latest => { accept(latest); setError('') }} />}
      {confirm && <>
        <h2 className="h5">{action} {user?.fullName}?</h2>
        <p>{!user?.isActive ? 'This user must sign in again.' : own
          ? 'Deactivation signs you out. Another active administrator must remain.'
          : 'This user will lose access immediately.'}</p>
        <button className={user?.isActive ? 'btn btn-danger me-2' : 'btn btn-primary me-2'} disabled={busy} onClick={changeState}>
          {busy ? 'Saving…' : action + ' user'}
        </button>
        <button className="btn btn-outline-secondary" disabled={busy} onClick={() => setConfirm(false)}>Cancel</button>
      </>}
      <form hidden={confirm} onSubmit={save}>
        <fieldset disabled={busy}>
          <label className="form-label" htmlFor="fullName">Full name</label>
          <input ref={name} className="form-control mb-3" id="fullName" name="fullName"
            required maxLength={150} defaultValue={user?.fullName} />
          <EmailField email={user?.email} />
          <label className="form-label" htmlFor="role">Role</label>
          <select className="form-select mb-3" id="role" name="role" defaultValue={user?.role ?? 'Technician'}>
            {roles.map(role => <option key={role}>{role}</option>)}
          </select>
          <ProfileField name="phoneNumber" label="Phone number" type="tel" limit={30} value={user?.phoneNumber} />
          <ProfileField name="specialization" label="Specialization" limit={100} value={user?.specialization} />
          {user && <p>Created <LocalTime value={user.createdAt} /> · Last login <LocalTime value={user.lastLoginAt} /></p>}
          {!own ? <PasswordField editing={!!user} /> : <p className="form-text">
            Change your password under My account. Changing your role signs you out. Another active administrator must remain before you change roles.
          </p>}
          <div className="d-flex gap-2 flex-wrap">
            <button className="btn btn-primary" type="submit" disabled={stale}>{busy ? 'Saving…' : 'Save user'}</button>
            <button className="btn btn-outline-secondary" type="button" onClick={() => onClose('')}>Cancel</button>
            {user && !stale && <button className={user.isActive ? 'btn btn-outline-danger ms-md-auto' : 'btn btn-outline-primary ms-md-auto'}
              type="button"
              onClick={() => { setConfirm(true); setError('') }}>{action}</button>}
          </div>
        </fieldset>
      </form>
    </div>
  </section>
}

export function Users() {
  const page = usePage<User>('users')
  const users = page.items
  const [editing, setEditing] = useState<User | null>()
  const [success, setSuccess] = useState('')
  const heading = useRef<HTMLHeadingElement>(null)

  function close(message: string) {
    setEditing(undefined)
    setSuccess(message)
    page.load()
  }

  useEffect(() => {
    if (editing === undefined) heading.current?.focus()
  }, [editing])

  if (editing !== undefined) return <AccountForm user={editing ?? undefined} onClose={close} />

  return <>
    <div className="d-flex justify-content-between align-items-center mb-4">
      <h1 ref={heading} tabIndex={-1} className="mb-0">Users</h1>
      <button className="btn btn-primary" disabled={!users} onClick={() => setEditing(null)}>
        <span aria-hidden="true">+ </span>Add user
      </button>
    </div>
    <Notice message={success} success />
    {!users ? <PageLoading error={page.error} retry={page.load} label="users" /> :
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
    <PageButtons {...page} />
  </>
}

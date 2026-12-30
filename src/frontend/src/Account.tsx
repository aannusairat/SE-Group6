import { useState, type FormEvent } from 'react'
import { useAuth } from './Auth'
import { type User } from './api'
import { Conflict, useVersion } from './Conflict'
import { Notice } from './Shared'
import { AccountDetails } from './Users'

export function Account({ user }: { user: User }) {
  const { request, passwordChanged } = useAuth()
  const { record, stale, accept, handleError } = useVersion(user)
  const [editing, setEditing] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const currentPassword = fields.get('currentPassword')
    const newPassword = fields.get('newPassword')
    const confirmation = fields.get('confirmation')
    if (newPassword !== confirmation || !String(newPassword).trim()) {
      setError('Enter a valid new password and matching confirmation.')
      return
    }
    setError('')
    setBusy(true)
    try {
      await request<void>('auth/change-password', 'POST',
        { currentPassword, newPassword, confirmation, expectedVersion: record!.version })
      passwordChanged()
    } catch (error) {
      setError(handleError(error))
    } finally {
      setBusy(false)
    }
  }

  return <section className="editor">
    <h1>My account</h1>
    <Notice message={error} />
    {stale && <Conflict<User> path="auth/me" show={latest => <AccountDetails user={latest} />}
      accept={latest => { accept(latest); setError('') }} />}
    {editing ? <form onSubmit={save} className="border rounded-3 p-4">
      <fieldset disabled={busy}>
        <p>Use 12–128 characters. Changing your password signs you out of every session.</p>
        <label htmlFor="currentPassword" className="form-label">Current password</label>
        <input autoFocus id="currentPassword" name="currentPassword" type="password" required maxLength={128}
          autoComplete="current-password" className="form-control mb-3" />
        <label htmlFor="newPassword" className="form-label">New password</label>
        <input id="newPassword" name="newPassword" type="password" required minLength={12} maxLength={128}
          autoComplete="new-password" className="form-control mb-3" />
        <label htmlFor="confirmation" className="form-label">Confirm new password</label>
        <input id="confirmation" name="confirmation" type="password" required minLength={12} maxLength={128}
          autoComplete="new-password" className="form-control mb-3" />
        <div className="d-flex flex-wrap gap-2">
          <button type="submit" className="btn btn-primary" disabled={stale}>Save password</button>
          <button type="button" className="btn btn-outline-secondary"
            onClick={() => { setEditing(false); setError('') }}>Cancel</button>
        </div>
      </fieldset>
    </form> : <div className="border rounded-3 p-4">
      <AccountDetails user={record!} />
      <button className="btn btn-primary" onClick={() => setEditing(true)}>Change password</button>
    </div>}
  </section>
}

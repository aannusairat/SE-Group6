import { useState, type FormEvent } from 'react'
import { ApiError, errorMessage, type User } from './api'
import { useAuth } from './Auth'
import { isStale } from './Conflict'
import { useRouter, useUnsaved } from './router'
import { Avatar } from './Shell'
import { Button, LinkButton } from './ui/Button'
import { PageHeader, Panel } from './ui/Data'
import { Notice } from './ui/Feedback'
import { PasswordField, useForm } from './ui/Form'
import { UserText } from './ui/Format'
import { newPassword } from './ui/validate'
import { ProfileFacts } from './Users'

function PasswordForm({ user }: { user: User }) {
  const { request, passwordChanged } = useAuth()
  const { navigate } = useRouter()
  const [version, setVersion] = useState(user.version)
  const [stale, setStale] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const form = useForm({ currentPassword: '', newPassword: '', confirmation: '' }, {
    currentPassword: value => value ? '' : 'Enter your current password.',
    newPassword: newPassword(),
    confirmation: (value, values) => !value ? 'Enter the new password again.' : value === values.newPassword ? '' : 'This does not match the new password.',
  })
  useUnsaved(form.dirty)

  async function save(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (stale || !form.validate()) return
    setBusy(true)
    try {
      await request<void>('auth/change-password', 'POST', { ...form.values, expectedVersion: version })
      navigate('account', { saved: true, replace: true })
      passwordChanged()
    } catch (error) {
      if (isStale(error)) setStale(true)
      else if (error instanceof ApiError && error.type === 'urn:mms:current-password') form.fail('currentPassword', error.message)
      else setError(errorMessage(error))
      setBusy(false)
    }
  }

  async function reload() {
    setBusy(true)
    setError('')
    try {
      setVersion((await request<User>('auth/me')).version)
      setStale(false)
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return <>
    <PageHeader title="Change password" back={{ href: '#account', label: 'My account' }} />
    <Notice>{error}</Notice>
    {stale && <Notice tone="caution" action={<Button small busy={busy} icon="refresh" onClick={reload}>Reload account</Button>}>
      An administrator changed your account after you opened this page. Reload it, then save your password again.
    </Notice>}
    <form className="form panel" noValidate onSubmit={save}>
      <fieldset disabled={busy}>
        <Notice tone="info">Changing your password signs you out of every session, including this one.</Notice>
        <div className="fields">
          <PasswordField {...form.field('currentPassword')} label="Current password" autoComplete="current-password" />
          <span />
          <PasswordField {...form.field('newPassword')} label="New password" autoComplete="new-password" hint="Use 12–128 characters." />
          <PasswordField {...form.field('confirmation')} label="Confirm new password" autoComplete="new-password" />
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={stale}>Change password</Button>
          <Button onClick={() => navigate('account')}>Cancel</Button>
        </div>
      </fieldset>
    </form>
  </>
}

export function Account() {
  const user = useAuth().user!
  const { path } = useRouter()
  if (path[1] === 'password') return <PasswordForm user={user} />
  return <>
    <PageHeader title="My account" actions={<LinkButton icon="lock" href="#account/password">Change password</LinkButton>} />
    <Panel>
      <div className="profile-head"><Avatar name={user.fullName} large /><div><h2><UserText>{user.fullName}</UserText></h2><p>{user.role}</p></div></div>
      <ProfileFacts user={user} />
      <p className="field-hint" style={{ marginTop: 'var(--s6)' }}>An administrator updates these details.</p>
    </Panel>
  </>
}

import { useState, type FormEvent, type ReactNode } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Button } from './ui/Button'
import { EntryGauge } from './ui/Charts'
import { Notice } from './ui/Feedback'
import { PasswordField, TextField, useForm } from './ui/Form'
import { Wordmark } from './ui/Icon'
import { email } from './ui/validate'

export function Entry({ children }: { children: ReactNode }) {
  return <div className="entry">
    <header className="entry-side">
      <EntryGauge />
      <Wordmark />
      <div className="entry-intro">
        <p>Maintenance Management System</p>
        <p>Equipment records, maintenance requests and every decision in one place.</p>
      </div>
    </header>
    <main className="entry-main"><div className="entry-panel">{children}</div></main>
  </div>
}

export function Login() {
  const { signIn, notice } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const form = useForm({ email: '', password: '' }, {
    email: email(), password: value => value ? value.length > 128 ? 'Use at most 128 characters.' : '' : 'Enter your password.',
  })

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (!form.validate()) return
    setBusy(true)
    try {
      await signIn(form.values.email.trim(), form.values.password)
    } catch (error) {
      setError(error instanceof ApiError && error.status === 401 ? 'Invalid email or password.' : errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return <Entry>
    <h1>Sign in</h1>
    {error ? <Notice>{error}</Notice> : <Notice tone={notice.success ? 'success' : 'info'}>{notice.text}</Notice>}
    <form noValidate onSubmit={submit}>
      <TextField {...form.field('email')} label="Email" type="email" autoComplete="username" />
      <PasswordField {...form.field('password')} label="Password" autoComplete="current-password" />
      <Button type="submit" kind="primary" busy={busy}>{busy ? 'Signing in…' : 'Sign in'}</Button>
    </form>
    <p className="entry-help">An administrator creates accounts and resets forgotten passwords.</p>
  </Entry>
}

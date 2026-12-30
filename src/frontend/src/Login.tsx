import { useState, type FormEvent, type ReactNode } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Button } from './ui/Button'
import { Notice } from './ui/Feedback'
import { PasswordField, TextField, useForm } from './ui/Form'
import { Wordmark } from './ui/Icon'
import { email } from './ui/validate'

// A gauge face: 101 divisions over 270 degrees, with a longer line at every fifth and tenth.
const divisions = Array.from({ length: 101 }, (_, index) => {
  const angle = (135 + index * 2.7) * Math.PI / 180
  const inner = index % 10 === 0 ? 404 : index % 5 === 0 ? 430 : 446
  const point = (radius: number) => (500 + radius * Math.cos(angle)).toFixed(1) + ' ' + (500 + radius * Math.sin(angle)).toFixed(1)
  return { major: index % 10 === 0, path: 'M' + point(inner) + 'L' + point(470) }
})
const lines = (major: boolean) => divisions.filter(line => line.major === major).map(line => line.path).join('')

function Gauge() {
  return <svg className="entry-gauge" viewBox="0 0 1000 1000" aria-hidden="true" focusable="false">
    <circle className="gauge-face" cx="500" cy="500" r="498" />
    <circle className="gauge-ring" cx="500" cy="500" r="340" />
    <path className="gauge-minor" d={lines(false)} />
    <path className="gauge-major" d={lines(true)} />
    <g className="gauge-needle"><path d="M500 500H54" /><circle cx="500" cy="500" r="26" /></g>
  </svg>
}

export function Entry({ children }: { children: ReactNode }) {
  return <div className="entry">
    <header className="entry-side">
      <Gauge />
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

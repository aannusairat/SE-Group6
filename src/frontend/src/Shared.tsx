import { useState } from 'react'

export function Notice({ message, success = false }: { message: string; success?: boolean }) {
  if (!message) return null
  return <div className={'alert alert-' + (success ? 'success' : 'danger')} role={success ? 'status' : 'alert'}>
    {message}
  </div>
}

export function PasswordField({ editing = false, login = false }) {
  const [show, setShow] = useState(false)
  return <div className="mb-4">
    <label htmlFor="password" className="form-label">{editing ? 'New password (optional)' : 'Password'}</label>
    <div className="input-group">
      <input className="form-control" type={show ? 'text' : 'password'} name="password" id="password"
        autoComplete={login ? 'current-password' : 'new-password'} required={!editing}
        minLength={login ? 1 : 12} maxLength={128} aria-describedby={login ? undefined : 'password-hint'} />
      <button className="btn btn-outline-secondary" type="button" onClick={() => setShow(!show)}>
        {show ? 'Hide' : 'Show'}
      </button>
    </div>
    {!login && <div className="form-text" id="password-hint">Use 12–128 characters.</div>}
  </div>
}

export function EmailField({ email = '', login = false }) {
  return <div className="mb-3">
    <label className="form-label" htmlFor="email">Email</label>
    <input className="form-control" id="email" name="email" type="email" required maxLength={254}
      autoComplete={login ? 'username' : 'off'} defaultValue={email} />
  </div>
}

export function ProfileField({ name, label, value, limit, required = false, type = 'text' }: {
  name: string
  label: string
  value?: string | null
  limit?: number
  required?: boolean
  type?: 'text' | 'email' | 'tel' | 'date' | 'textarea'
}) {
  const props = { name, id: name, defaultValue: value ?? '', maxLength: limit, required, className: 'form-control mb-3' }
  return <>
    <label className="form-label" htmlFor={name}>{label}{required ? '' : ' (optional)'}</label>
    {type === 'textarea' ? <textarea {...props} rows={3} /> : <input {...props} type={type} />}
  </>
}

export function LocalTime({ value }: { value: string | null }) {
  return value ? <time dateTime={value}>{new Date(value).toLocaleString()}</time> : 'Unknown'
}

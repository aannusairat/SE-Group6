import { useEffect, useId, useRef, useState, type FocusEvent, type KeyboardEvent, type ReactNode } from 'react'
import { IconButton } from './Button'
import { Icon } from './Icon'
import { trimText, type Rule } from './validate'

type Values = Record<string, string>

// A draft fills the form with unsaved entries, so they still count as changes.
export function useForm<T extends Values>(initial: T, rules: { [K in keyof T]?: Rule }, draft?: Values) {
  const [base, setBase] = useState(initial)
  const [values, setValues] = useState<T>({ ...initial, ...draft })
  const [errors, setErrors] = useState<{ [K in keyof T]?: string }>({})
  const [target, setTarget] = useState<{ name: string }>()
  const names = Object.keys(initial) as (keyof T & string)[]
  const check = (name: keyof T & string, current: T) => {
    // A partly typed date has an empty value. Only the browser knows it is incomplete.
    const input = document.getElementById(name)
    if (input instanceof HTMLInputElement && input.validity.badInput) return 'Enter a complete date or clear it.'
    return rules[name]?.(current[name], current) ?? ''
  }

  function set(name: keyof T & string, value: string) {
    const next = { ...values, [name]: value }
    setValues(next)
    // Clear a shown error as soon as it is fixed. Never add one while the user types.
    if (errors[name]) setErrors({ ...errors, [name]: check(name, next) })
  }

  // Focus after rendering, because the form is still disabled while a save is refused.
  useEffect(() => { if (target) document.getElementById(target.name)?.focus() }, [target])

  return {
    values, set,
    dirty: names.some(name => values[name] !== base[name]),
    validate() {
      const found = Object.fromEntries(names.map(name => [name, check(name, values)])) as { [K in keyof T]?: string }
      setErrors(found)
      const first = names.find(name => found[name])
      if (first) setTarget({ name: first })
      return !first
    },
    fail(name: keyof T & string, message: string) {
      setErrors({ ...errors, [name]: message })
      setTarget({ name })
    },
    // A value chosen from a list needs no further check.
    accept(name: keyof T & string, value: string) {
      setValues({ ...values, [name]: value })
      setErrors({ ...errors, [name]: '' })
    },
    // Compare further edits with the record that is now saved.
    rebase: (saved: T) => setBase(saved),
    reset(saved: T) { setBase(saved); setValues(saved); setErrors({}) },
    field: (name: keyof T & string) => ({
      name, value: values[name], error: errors[name], onChange: (value: string) => set(name, value),
      onBlur: (event: FocusEvent) => {
        // A new message would move the button under the pointer and lose the click.
        if (event.relatedTarget?.closest('button, a')) return
        if (trimText(values[name]) && values[name] !== base[name]) setErrors({ ...errors, [name]: check(name, values) })
      },
    }),
  }
}

interface FieldProps {
  name: string
  value: string
  error?: string
  onChange: (value: string) => void
  onBlur?: (event: FocusEvent) => void
  label: string
  hint?: ReactNode
  optional?: boolean
}

function Field({ name, label, error, hint, optional, children, wide }: Pick<FieldProps, 'name' | 'label' | 'error' | 'hint' | 'optional'>
  & { children: ReactNode; wide?: boolean }) {
  return <div className={'field' + (wide ? ' field-wide' : '') + (error ? ' field-invalid' : '')}>
    <label htmlFor={name}>{label}{optional && <span className="optional"> (optional)</span>}</label>
    {children}
    {hint && <p className="field-hint" id={name + '-hint'}>{hint}</p>}
    <p className="field-error" id={name + '-error'}>{error && <><Icon name="alert" size={14} />{error}</>}</p>
  </div>
}

const described = (name: string, error?: string, hint?: ReactNode) => ({
  'aria-invalid': !!error || undefined,
  'aria-describedby': [hint && name + '-hint', error && name + '-error'].filter(Boolean).join(' ') || undefined,
})

export function TextField({ name, value, error, onChange, onBlur, label, hint, optional, type = 'text', rows, limit, autoComplete = 'off', inputMode }:
  FieldProps & { type?: 'text' | 'email' | 'tel' | 'date' | 'datetime-local'; inputMode?: 'decimal' | 'numeric'; rows?: number; limit?: number; autoComplete?: string }) {
  const length = trimText(value).length
  const props = {
    id: name, name, value, autoComplete, onBlur, required: !optional, className: 'control', ...described(name, error, hint),
    // Phone numbers, emails and dates always read left to right.
    dir: type === 'text' && !inputMode ? 'auto' : 'ltr',
  }
  // Four-digit years only.
  const time = type === 'datetime-local' ? 'T00:00' : ''
  return <Field name={name} label={label} error={error} optional={optional} wide={!!rows}
    hint={hint}>
    {rows ? <>
      <textarea {...props} rows={rows} onChange={event => onChange(event.target.value)} />
      {limit && length > limit * .8 && <span className={'counter' + (length > limit ? ' counter-over' : '')} aria-hidden="true">
        {length.toLocaleString('en')} / {limit.toLocaleString('en')}
      </span>}
    </> : <input {...props} type={type} inputMode={inputMode} min={type.startsWith('date') ? '1900-01-01' + time : undefined}
      max={type.startsWith('date') ? '9999-12-31' + time : undefined}
      onChange={event => onChange(event.target.value)} />}
  </Field>
}

export function SelectField({ name, value, error, onChange, onBlur, label, hint, options }:
  FieldProps & { options: readonly (readonly [string, string])[] }) {
  return <Field name={name} label={label} error={error} hint={hint}>
    <span className="select">
      <select id={name} name={name} className="control" value={value} onBlur={onBlur} {...described(name, error, hint)}
        onChange={event => onChange(event.target.value)}>
        {options.map(([key, text]) => <option key={key} value={key}>{text}</option>)}
      </select>
      <Icon name="down" />
    </span>
  </Field>
}

export function PasswordField({ name, value, error, onChange, onBlur, label, hint, optional, autoComplete }:
  FieldProps & { autoComplete: 'current-password' | 'new-password' }) {
  const [show, setShow] = useState(false)
  return <Field name={name} label={label} error={error} hint={hint} optional={optional}>
    <span className="reveal">
      <input id={name} name={name} className="control" type={show ? 'text' : 'password'} value={value} dir="ltr" required={!optional}
        autoComplete={autoComplete} onBlur={onBlur} {...described(name, error, hint)} onChange={event => onChange(event.target.value)} />
      <IconButton icon={show ? 'eyeOff' : 'eye'} label={(show ? 'Hide ' : 'Show ') + label.toLowerCase()} onClick={() => setShow(!show)} />
    </span>
  </Field>
}

export interface Option {
  key: string
  text: string
  detail?: ReactNode
}

// A text input with server-side suggestions. With allowCustom, any typed value is valid.
export function Combobox({ name, value, error, onChange, onBlur, label, hint, optional, allowCustom = false, load, onPick, placeholder, wide }:
  FieldProps & {
    allowCustom?: boolean
    load: (search: string, signal: AbortSignal) => Promise<{ options: Option[]; total?: number }>
    onPick?: (option: Option) => void
    placeholder?: string
    wide?: boolean
  }) {
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [active, setActive] = useState(-1)
  const [result, setResult] = useState<{ options: Option[]; total?: number; failed?: boolean }>()
  const [attempt, setAttempt] = useState(0)
  const list = useRef<HTMLUListElement>(null)
  const latestLoad = useRef(load)
  latestLoad.current = load
  const id = useId()

  useEffect(() => {
    if (!open) return
    const controller = new AbortController()
    const timer = window.setTimeout(() => {
      latestLoad.current(search, controller.signal)
        .then(found => {
          if (controller.signal.aborted) return
          setResult(found)
          // The marked position now holds another option.
          setActive(-1)
        })
        .catch(() => { if (!controller.signal.aborted) setResult({ options: [], failed: true }) })
    }, search ? 180 : 0)
    return () => { window.clearTimeout(timer); controller.abort() }
  }, [open, search, attempt])

  const typed = trimText(search)
  const options = result?.options ?? []
  const custom: Option[] = allowCustom && result && typed && !options.some(option => option.text === typed)
    ? [{ key: '', text: typed }] : []
  const choices = [...options, ...custom]

  useEffect(() => { list.current?.querySelector('[aria-selected="true"]')?.scrollIntoView({ block: 'nearest' }) }, [active])

  function show() {
    if (open) return
    setSearch('')
    setActive(-1)
    setOpen(true)
  }

  function pick(option: Option) {
    if (onPick) onPick(option)
    else onChange(option.text)
    setOpen(false)
  }

  function keyDown(event: KeyboardEvent) {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault()
      if (!open) return show()
      if (!choices.length) return
      const step = event.key === 'ArrowDown' ? 1 : -1
      setActive(active < 0 && step < 0 ? choices.length - 1 : (active + step + choices.length) % choices.length)
    } else if (event.key === 'Enter' && open) {
      event.preventDefault()
      if (choices[active]) pick(choices[active])
      else setOpen(false)
    } else if (event.key === 'Escape' && open) {
      event.preventDefault()
      event.stopPropagation()
      setOpen(false)
    }
  }

  const message = !result ? 'Loading suggestions…'
    : result.failed ? (allowCustom ? 'Suggestions are unavailable. You can still type a value.' : 'The list is unavailable.')
    : !choices.length ? (allowCustom ? 'No saved values yet. Type a new one.' : 'No match. Try another name or tag.')
    : result.total && result.total > options.length ? 'Showing ' + options.length + ' of ' + result.total.toLocaleString('en') + '. Keep typing to narrow the list.' : ''

  return <Field name={name} label={label} error={error} hint={hint} optional={optional} wide={wide}>
    <span className="combobox" onBlur={event => {
      if (event.currentTarget.contains(event.relatedTarget)) return
      setOpen(false)
      onBlur?.(event)
    }}>
      <input id={name} name={name} className="control" value={value} role="combobox" autoComplete="off" dir="auto" placeholder={placeholder}
        required={!optional} aria-expanded={open} aria-controls={id} aria-autocomplete="list"
        aria-activedescendant={open && active >= 0 && choices[active] ? id + '-' + active : undefined}
        {...described(name, error, hint)} onClick={show} onKeyDown={keyDown}
        onChange={event => { onChange(event.target.value); setSearch(event.target.value); setActive(-1); setOpen(true) }} />
      <Icon name="down" />
      {open && <div className="combobox-panel" onMouseDown={event => event.preventDefault()}>
        <ul id={id} ref={list} role="listbox" aria-label={label + ' suggestions'}>
          {choices.map((option, index) => <li key={option.key} id={id + '-' + index} role="option" aria-selected={index === active}
            onMouseMove={() => { if (active !== index) setActive(index) }} onClick={() => pick(option)}>
            {option === custom[0] ? <span><Icon name="plus" size={14} /> Use “<bdi>{option.text}</bdi>”</span>
              : <><bdi>{option.text}</bdi>{option.detail}</>}
          </li>)}
        </ul>
        {message && <p className="combobox-message">{message}
          {result?.failed && <button type="button" className="text-button" onClick={() => { setResult(undefined); setAttempt(attempt + 1) }}>Try again</button>}
        </p>}
      </div>}
      <span className="visually-hidden" role="status">{open && result ? (choices.length ? choices.length + ' suggestions. ' : '') + message : ''}</span>
    </span>
  </Field>
}

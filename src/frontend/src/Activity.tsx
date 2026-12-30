import { useState, type FormEvent } from 'react'
import { PageButtons, PageLoading, usePage } from './Pages'
import { LocalTime, Notice } from './Shared'

const events = {
  UserCreated: 'User created',
  UserUpdated: 'User details updated',
  RoleChanged: 'User role changed',
  UserDeactivated: 'User deactivated',
  UserReactivated: 'User reactivated',
  PasswordReset: 'Password reset by an administrator',
  PasswordChanged: 'Own password changed',
  FacilityUpdated: 'Facility updated',
  EquipmentRegistered: 'Equipment registered',
  EquipmentUpdated: 'Equipment updated',
}

interface Entry {
  activityId: number
  eventType: keyof typeof events
  occurredAt: string
  actorId: number
  actorName: string
  targetId: number
  targetName: string
  assetTag: string | null
}

function ActivityList({ query }: { query: string }) {
  const page = usePage<Entry>('activity' + query)
  return <>
    {!page.items ? <PageLoading error={page.error} retry={page.load} label="activity" /> :
      !page.items.length ? <p>{query ? 'No activity matches these filters.' : 'No activity recorded yet.'}</p> :
      <ul className="list-group">
        {page.items.map(entry => <li key={entry.activityId} className="list-group-item py-3">
          <h2 className="h6 mb-1">{events[entry.eventType]}</h2>
          <div>{entry.targetName} · {entry.assetTag ?? '#' + entry.targetId}</div>
          <small className="text-secondary">
            By {entry.actorName} (user #{entry.actorId}) · <LocalTime value={entry.occurredAt} />
          </small>
        </li>)}
      </ul>}
    <PageButtons {...page} />
  </>
}

export function Activity() {
  const [filter, setFilter] = useState({ query: '', run: 0 })
  const [error, setError] = useState('')

  function show(query: string) {
    setError('')
    setFilter(({ run }) => ({ query, run: run + 1 }))
  }

  function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const value = (name: string) => String(fields.get(name)).trim()
    const from = value('from')
    const to = value('to')
    if (from && to && from > to) {
      setError('The start date must not be after the end date.')
      return
    }
    const query = new URLSearchParams()
    for (const name of ['eventType', 'actor', 'search'])
      if (value(name)) query.set(name, value(name))
    // The dates are local days, so the exclusive end is the start of the next local day.
    if (from) query.set('from', new Date(from + 'T00:00').toISOString())
    if (to) {
      const end = new Date(to + 'T00:00')
      end.setDate(end.getDate() + 1)
      query.set('before', end.toISOString())
    }
    show(query.size ? '?' + query : '')
  }

  return <>
    <h1>Activity log</h1>
    <Notice message={error} />
    <form className="row g-3 mb-4" onSubmit={apply} onReset={() => show('')}>
      <div className="col-md-4">
        <label className="form-label" htmlFor="eventType">Activity</label>
        <select className="form-select" id="eventType" name="eventType">
          <option value="">All activity</option>
          {Object.entries(events).map(([type, label]) => <option key={type} value={type}>{label}</option>)}
        </select>
      </div>
      <div className="col-md-4">
        <label className="form-label" htmlFor="actor">Performed by</label>
        <input className="form-control" id="actor" name="actor" type="search" maxLength={200} />
      </div>
      <div className="col-md-4">
        <label className="form-label" htmlFor="search">User, facility or equipment</label>
        <input className="form-control" id="search" name="search" type="search" maxLength={200} />
      </div>
      <div className="col-sm-6 col-md-4">
        <label className="form-label" htmlFor="from">From</label>
        <input className="form-control" id="from" name="from" type="date" min="2000-01-01" max="9998-12-31" />
      </div>
      <div className="col-sm-6 col-md-4">
        <label className="form-label" htmlFor="to">To</label>
        <input className="form-control" id="to" name="to" type="date" min="2000-01-01" max="9998-12-31" />
      </div>
      <div className="col-md-4 d-flex align-items-end gap-2">
        <button type="submit" className="btn btn-primary">Apply</button>
        <button type="reset" className="btn btn-outline-secondary">Clear</button>
      </div>
    </form>
    <ActivityList key={filter.run} query={filter.query} />
  </>
}

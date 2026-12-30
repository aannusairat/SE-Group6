import { useEffect, useState, type FormEvent } from 'react'
import { Conflict, useVersion } from './Conflict'
import { useAuth } from './Auth'
import { errorMessage } from './api'
import { Notice, ProfileField } from './Shared'

interface FacilityInfo {
  version: number
  name: string
  location: string
  description: string | null
  contactEmail: string | null
  contactPhone: string | null
}

function Details({ facility }: { facility: FacilityInfo }) {
  return <dl className="account text-break">
    <dt>Facility name</dt><dd>{facility.name}</dd>
    <dt>Location</dt><dd>{facility.location}</dd>
    <dt>Description</dt><dd style={{ whiteSpace: 'pre-wrap' }}>{facility.description || '—'}</dd>
    <dt>Contact email</dt><dd>{facility.contactEmail || '—'}</dd>
    <dt>Contact phone</dt><dd>{facility.contactPhone || '—'}</dd>
  </dl>
}

export function Facility() {
  const { request } = useAuth()
  const { record: facility, stale, handleError, accept: setFacility } = useVersion<FacilityInfo>()
  const [editing, setEditing] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    if (facility || error) return
    const controller = new AbortController()
    request<FacilityInfo>('facility', 'GET', undefined, controller.signal)
      .then(setFacility)
      .catch(error => { if (!controller.signal.aborted) setError(errorMessage(error)) })
    return () => controller.abort()
  }, [request, facility, error, setFacility])

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const details = {
      name: String(fields.get('name')).trim(), location: String(fields.get('location')).trim(),
      description: String(fields.get('description')).trim(), contactEmail: String(fields.get('contactEmail')).trim(),
      contactPhone: String(fields.get('contactPhone')).trim(),
    }
    if (!details.name || !details.location) {
      setError('Enter the facility name and location.')
      return
    }
    setError('')
    setBusy(true)
    try {
      await request<void>('facility', 'PUT', { ...details, expectedVersion: facility!.version })
      setFacility({ ...details, version: facility!.version + 1 })
      setEditing(false)
      setSaved(true)
    } catch (error) {
      setError(handleError(error))
    } finally {
      setBusy(false)
    }
  }

  return <section className="editor">
    <h1>Facility</h1>
    <Notice message={error} />
    <Notice message={saved ? 'Facility updated.' : ''} success />
    {!facility ? (error ? <button className="btn btn-primary" onClick={() => setError('')}>Retry</button>
      : <p role="status">Loading facility…</p>) :
      <div className="border rounded-3 p-4">
        {stale && <Conflict<FacilityInfo> path="facility" show={latest => <Details facility={latest} />}
          accept={latest => { setFacility(latest); setError('') }} />}
        {editing ? <form onSubmit={save}>
          <fieldset disabled={busy}>
            <label className="form-label" htmlFor="name">Facility name</label>
            <input autoFocus className="form-control mb-3" id="name" name="name" required maxLength={150} defaultValue={facility.name} />
            <label className="form-label" htmlFor="location">Location</label>
            <input className="form-control mb-4" id="location" name="location" required maxLength={200} defaultValue={facility.location} />
            <ProfileField name="description" label="Description" limit={2000} type="textarea" value={facility.description} />
            <ProfileField name="contactEmail" label="Contact email" limit={254} type="email" value={facility.contactEmail} />
            <ProfileField name="contactPhone" label="Contact phone" limit={30} type="tel" value={facility.contactPhone} />
            <button className="btn btn-primary me-2" type="submit" disabled={stale}>{busy ? 'Saving…' : 'Save facility'}</button>
            <button className="btn btn-outline-secondary" type="button" onClick={() => { setEditing(false); setError(''); if (stale) setFacility(undefined) }}>Cancel</button>
          </fieldset>
        </form> : <>
          <Details facility={facility} />
          <button className="btn btn-primary" onClick={() => { setEditing(true); setSaved(false) }}>Edit facility</button>
        </>}
      </div>}
  </section>
}

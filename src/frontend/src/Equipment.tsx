import { useState, type FormEvent } from 'react'
import { PageButtons, PageLoading, usePage } from './Pages'
import { Conflict, useVersion } from './Conflict'
import { useAuth } from './Auth'
import { ApiError, errorMessage } from './api'
import { Notice } from './Shared'

const statuses = {
  Operational: 'Operational',
  UnderMaintenance: 'Under maintenance',
  OutOfService: 'Out of service',
}

export interface Item {
  version: number
  equipmentId: number
  name: string
  assetTag: string
  description: string | null
  status: keyof typeof statuses
}

export function Status({ status }: { status: Item['status'] }) {
  const color = status === 'Operational' ? 'success' : status === 'UnderMaintenance' ? 'warning' : 'danger'
  return <span className={'badge text-bg-' + color}>{statuses[status]}</span>
}

function EquipmentForm({ item: initial, close }: { item?: Item; close: (message: string) => void }) {
  const { request } = useAuth()
  const { record: item, stale, handleError, accept } = useVersion(initial)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const name = String(fields.get('name')).trim()
    const assetTag = String(fields.get('assetTag') ?? '').trim()
    if (!name || (!item && !assetTag)) {
      setError('Enter an equipment name and asset tag.')
      return
    }
    const changes = { name, description: fields.get('description'), status: fields.get('status') }
    setBusy(true)
    setError('')
    try {
      if (item) await request<void>('equipment/' + item.equipmentId, 'PUT', { ...changes, expectedVersion: item.version })
      else await request<void>('equipment', 'POST', { ...changes, assetTag })
      close(item ? 'Equipment updated.' : 'Equipment registered.')
    } catch (error) {
      setError(!item && error instanceof ApiError && error.status === 400
        ? 'Check the equipment fields. Use a visible asset tag without hidden characters.'
        : handleError(error))
    } finally {
      setBusy(false)
    }
  }

  return <section className="editor">
    <h1>{item ? 'Edit equipment' : 'Register equipment'}</h1>
    <Notice message={error} />
    {stale && <Conflict<Item> path={'equipment/' + item!.equipmentId}
      show={latest => <p>{latest.name} · {statuses[latest.status]} · {latest.description}</p>}
      accept={latest => { accept(latest); setError('') }} />}
    <form className="border rounded-3 p-4" onSubmit={save}>
      <fieldset disabled={busy}>
        <label className="form-label" htmlFor="assetTag">Asset tag</label>
        <input className="form-control mb-3" id="assetTag" name="assetTag" required maxLength={64}
          autoFocus={!item} readOnly={!!item} defaultValue={item?.assetTag} />
        <label className="form-label" htmlFor="name">Equipment name</label>
        <input className="form-control mb-3" id="name" name="name" required maxLength={100}
          autoFocus={!!item} defaultValue={item?.name} />
        <label className="form-label" htmlFor="description">Description (optional)</label>
        <textarea className="form-control mb-3" id="description" name="description" rows={3}
          maxLength={2000} defaultValue={item?.description ?? ''} />
        <label className="form-label" htmlFor="status">Status</label>
        <select className="form-select mb-4" id="status" name="status" defaultValue={item?.status}>
          {Object.entries(statuses).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
        </select>
        <div className="d-flex gap-2 flex-wrap">
          <button className="btn btn-primary" type="submit" disabled={stale}>{busy ? 'Saving…' : 'Save equipment'}</button>
          <button className="btn btn-outline-secondary" type="button" onClick={() => close('')}>Cancel</button>
        </div>
      </fieldset>
    </form>
  </section>
}

export function Equipment() {
  const { user, request } = useAuth()
  const admin = user?.role === 'Administrator'
  const page = usePage<Omit<Item, 'description'>>('equipment')
  const items = page.items
  const [opening, setOpening] = useState(false)
  const [selected, setSelected] = useState<Item>()
  const [editing, setEditing] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  async function open(id: number) {
    setOpening(true)
    setError('')
    setMessage('')
    try {
      setSelected(await request<Item>('equipment/' + id))
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setOpening(false)
    }
  }

  function close(message: string) {
    setEditing(false)
    setMessage(message)
    page.load()
    setSelected(undefined)
  }

  if (editing) return <EquipmentForm item={selected} close={close} />
  if (selected) return <section className="editor">
    <h1>Equipment details</h1>
    <div className="border rounded-3 p-4">
      <dl className="account">
        <dt>Asset tag</dt><dd>{selected.assetTag}</dd>
        <dt>Equipment name</dt><dd>{selected.name}</dd>
        <dt>Status</dt><dd><Status status={selected.status} /></dd>
        <dt>Description</dt><dd className="text-break" style={{ whiteSpace: 'pre-wrap' }}>{selected.description || 'No description'}</dd>
      </dl>
      <div className="d-flex flex-wrap gap-2">
        {admin && <button className="btn btn-primary" onClick={() => setEditing(true)}>Edit equipment</button>}
        <button className="btn btn-outline-secondary" onClick={() => setSelected(undefined)}>Back to equipment</button>
      </div>
    </div>
  </section>

  return <>
    <div className="d-flex flex-wrap gap-3 justify-content-between align-items-center mb-4">
      <h1 className="mb-0">Equipment</h1>
      {admin && <button className="btn btn-primary" disabled={!items || opening} onClick={() => setEditing(true)}>Register equipment</button>}
    </div>
    <Notice message={message} success />
    <Notice message={error} />
    {!items ? <PageLoading error={page.error} retry={page.load} label="equipment" />
      : !items.length ? <p>No equipment registered.</p>
      : <div className="border rounded-3 overflow-hidden">
        <table className="table align-middle mb-0">
          <thead><tr><th>Equipment</th><th>Status</th><th><span className="visually-hidden">Actions</span></th></tr></thead>
          <tbody>{items.map(item => <tr key={item.equipmentId}>
            <td><strong>{item.name}</strong><small className="d-block text-secondary">{item.assetTag}</small></td>
            <td><Status status={item.status} /></td>
            <td className="text-end"><button className="btn btn-outline-secondary btn-sm" aria-label={`Details for ${item.assetTag}`}
              disabled={opening} onClick={() => open(item.equipmentId)}>Details</button></td>
          </tr>)}</tbody>
        </table>
      </div>}
    <PageButtons {...page} disabled={opening} />
  </>
}

import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Status, type Item } from './Equipment'
import { Notice } from './Shared'

interface MaintenanceRequest {
  requestId: number
  assetTag: string
  equipmentName: string
  equipmentStatus: Item['status']
  technicianName: string
  description: string
  status: 'Pending' | 'Approved' | 'Rejected'
  submittedAt: string
  respondedAt: string | null
  rejectionReason: string | null
}

function requestText(value: FormDataEntryValue | null) {
  return String(value ?? '').replace(/^\p{White_Space}+|\p{White_Space}+$/gu, '')
}

function Timestamp({ value }: { value: string }) {
  return <time dateTime={value}>{new Date(value).toLocaleString()}</time>
}

type Decision = { item: MaintenanceRequest; action: 'approve' | 'reject' }
type Refresh = { id: number; outcome: 'saved' | 'conflict' | 'unknown' }

function RequestBadge({ status }: { status: MaintenanceRequest['status'] }) {
  const colors = { Pending: 'text-bg-warning', Approved: 'text-bg-success', Rejected: 'text-bg-danger' }
  return <span className={'badge ' + colors[status]}>{status}</span>
}

function DecisionDialog({ decision, cancel, confirm }: {
  decision: Decision
  cancel: () => void
  confirm: (reason: string) => void
}) {
  const dialog = useRef<HTMLDialogElement>(null)
  const [error, setError] = useState('')
  const { item, action } = decision
  const rejecting = action === 'reject'
  const label = rejecting ? 'Reject' : 'Approve'

  useEffect(() => {
    const element = dialog.current!
    element.showModal()
    return () => element.close()
  }, [])

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const reason = requestText(new FormData(event.currentTarget).get('reason'))
    if (rejecting && !reason) {
      setError('Enter a reason for rejection.')
      return
    }
    if (reason.length > 2000) {
      setError('Use at most 2,000 UTF-16 code units for the rejection reason after trimming.')
      return
    }
    dialog.current?.close()
    confirm(reason)
  }

  return <dialog ref={dialog} className="request-dialog border-0 rounded-3 shadow p-4"
    aria-labelledby="decision-title" aria-describedby="decision-warning" onClose={cancel}>
    <form onSubmit={submit}>
      <h2 className="h4" id="decision-title">{label} request #{item.requestId}?</h2>
      <p>{item.equipmentName} · {item.assetTag}</p>
      <p id="decision-warning">This decision cannot be undone.</p>
      <Notice message={error} />
      {rejecting && <>
        <label htmlFor="reason" className="form-label">Rejection reason</label>
        <textarea id="reason" name="reason" className="form-control mb-3" required
          aria-invalid={!!error} aria-describedby="reason-hint" onChange={() => setError('')} />
        <p id="reason-hint" className="form-text">Up to 2,000 UTF-16 code units after trimming.</p>
      </>}
      <div className="d-flex flex-wrap gap-2">
        <button type="button" className="btn btn-outline-secondary" onClick={() => dialog.current?.close()}>Cancel</button>
        <button type="submit" className={rejecting ? 'btn btn-danger' : 'btn btn-success'}>{label}</button>
      </div>
    </form>
  </dialog>
}

function RequestDetails({ item, review, open }: {
  item: MaintenanceRequest
  review?: (decision: Decision) => void
  open?: (id: number) => void
}) {
  return <>
    <dl className="account">
      <dt>Equipment</dt><dd>{item.equipmentName} · {item.assetTag} <Status status={item.equipmentStatus} /></dd>
      <dt>Submitted by</dt><dd>{item.technicianName}</dd>
      <dt>Description</dt><dd style={{ whiteSpace: 'pre-wrap' }}>{item.description}</dd>
      <dt>Status</dt><dd><RequestBadge status={item.status} /></dd>
      <dt>Submitted</dt><dd><Timestamp value={item.submittedAt} /></dd>
      {item.respondedAt && <><dt>Responded</dt><dd><Timestamp value={item.respondedAt} /></dd></>}
      {item.rejectionReason && <><dt>Rejection reason</dt>
        <dd style={{ whiteSpace: 'pre-wrap' }}>{item.rejectionReason}</dd></>}
    </dl>
    <div className="d-flex flex-wrap gap-2">
      {open && <button className="btn btn-outline-secondary" aria-label={'Details for request ' + item.requestId}
        onClick={() => open(item.requestId)}>Details</button>}
      {review && item.status === 'Pending' && <>
        <button className="btn btn-success" aria-label={'Approve request ' + item.requestId}
          onClick={() => review({ item, action: 'approve' })}>Approve</button>
        <button className="btn btn-danger" aria-label={'Reject request ' + item.requestId}
          onClick={() => review({ item, action: 'reject' })}>Reject</button>
      </>}
    </div>
  </>
}

export function Requests({ technician }: { technician: boolean }) {
  const { request } = useAuth()
  const [items, setItems] = useState<MaintenanceRequest[]>()
  const [equipment, setEquipment] = useState<Item[]>([])
  const [selected, setSelected] = useState<MaintenanceRequest>()
  const [creating, setCreating] = useState(false)
  const [busy, setBusy] = useState(false)
  const [decision, setDecision] = useState<Decision>()
  const [refreshRequired, setRefreshRequired] = useState<Refresh>()
  const [refreshError, setRefreshError] = useState('')
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const [reload, setReload] = useState(0)
  const heading = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    Promise.all([
      request<MaintenanceRequest[]>('requests', 'GET', undefined, signal),
      technician ? request<Item[]>('equipment', 'GET', undefined, signal) : [],
    ]).then(([requests, equipment]) => {
      setItems(requests)
      setEquipment(equipment)
    }).catch(error => {
      if (!signal.aborted) setError(errorMessage(error))
    })
    return () => controller.abort()
  }, [request, technician, reload])

  useEffect(() => {
    heading.current?.focus()
  }, [creating, selected])

  function back() {
    setSelected(undefined)
    setCreating(false)
    setMessage('')
    setError('')
  }

  async function open(id: number) {
    setBusy(true)
    setMessage('')
    setError('')
    try {
      setSelected(await request<MaintenanceRequest>('requests/' + id))
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const description = requestText(fields.get('description'))
    if (!description) {
      setError('Enter a description of the maintenance issue.')
      return
    }
    if (description.length > 2000) {
      setError('Use at most 2,000 UTF-16 code units for the description after trimming.')
      return
    }
    setBusy(true)
    setError('')
    try {
      await request<void>('requests', 'POST', { equipmentId: Number(fields.get('equipmentId')), description })
      setCreating(false)
      setMessage('Maintenance request submitted.')
      setItems(undefined)
      setReload(value => value + 1)
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  async function review(reason: string) {
    if (!decision || busy || refreshRequired) return
    const { item, action } = decision
    setDecision(undefined)
    setBusy(true)
    setError('')
    setMessage('')
    const path = 'requests/' + item.requestId
    let outcome: Refresh['outcome'] = 'saved'
    try {
      await request<void>(path + '/' + action, 'POST', action === 'reject' ? { reason } : {})
      setMessage(action === 'approve' ? 'Request approved.' : 'Request rejected.')
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        outcome = 'conflict'
        setError(errorMessage(error))
      } else if (error instanceof ApiError && error.status < 500 && error.status !== 408) {
        setError(errorMessage(error))
        setBusy(false)
        return
      } else {
        outcome = 'unknown'
        setError('Decision outcome unconfirmed.')
      }
    }
    await refreshDecision({ id: item.requestId, outcome })
  }

  async function refreshDecision(refresh: Refresh) {
    setBusy(true)
    setRefreshRequired(refresh)
    setRefreshError('')
    try {
      const updated = await request<MaintenanceRequest>('requests/' + refresh.id)
      if (selected) setSelected(updated)
      else document.getElementById('request-' + refresh.id)?.focus()
      setItems(items => items?.map(item => item.requestId === updated.requestId ? updated : item))
      setRefreshRequired(undefined)
      if (refresh.outcome === 'unknown') {
        setError('')
        setMessage('Latest saved status: ' + updated.status + '.')
      }
    } catch (error) {
      setRefreshError('Refresh failed. Check the saved decision before continuing. ' + errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return <>
    <h1 ref={heading} tabIndex={-1}>{creating ? 'Submit maintenance request' :
      selected ? 'Request #' + selected.requestId : 'Maintenance requests'}</h1>
    <Notice message={error} />
    <Notice message={refreshError} />
    <Notice message={message} success />
    {busy && <p role="status">Working…</p>}
    {decision && <DecisionDialog decision={decision} cancel={() => setDecision(undefined)} confirm={review} />}
    {refreshRequired && !busy && <button autoFocus className="btn btn-primary mb-3"
      onClick={() => refreshDecision(refreshRequired)}>Retry refresh</button>}
    {creating || selected ? <section className="editor border rounded-3 p-4">
      <fieldset disabled={busy || !!refreshRequired}>
        {creating ? <form onSubmit={submit}>
          <label className="form-label" htmlFor="equipmentId">Equipment</label>
          <select id="equipmentId" name="equipmentId" className="form-select mb-3" required defaultValue="">
            <option value="">Select equipment</option>
            {equipment.map(item => <option key={item.equipmentId} value={item.equipmentId}>
              {item.assetTag} · {item.name}
            </option>)}
          </select>
          <label className="form-label" htmlFor="description">Description</label>
          <textarea id="description" name="description" className="form-control mb-3" required />
          <button type="submit" className="btn btn-primary">Submit request</button>
        </form> : selected && <RequestDetails item={selected} review={technician ? undefined : setDecision} />}
        <button className="btn btn-outline-secondary mt-3" onClick={back}>Back to requests</button>
      </fieldset>
    </section> : !items ? error
      ? <button className="btn btn-primary" onClick={() => { setError(''); setReload(value => value + 1) }}>Retry</button>
      : <p role="status">Loading requests…</p>
      : <>
        {technician && (equipment.length ? <button className="btn btn-primary mb-3" disabled={busy}
          onClick={() => { setCreating(true); setMessage(''); setError('') }}>Submit maintenance request</button>
          : <p>Register equipment before submitting a request.</p>)}
        {!items.length ? <p>No maintenance requests.</p> : !technician ?
          <fieldset disabled={busy || !!refreshRequired} className="d-grid gap-3">
            {items.map(item => <article key={item.requestId} className="border rounded-3 p-4">
              <h2 className="h5 mb-3" tabIndex={-1} id={'request-' + item.requestId}>Request #{item.requestId}</h2>
              <RequestDetails item={item} review={setDecision} open={open} />
            </article>)}
          </fieldset> : <div className="border rounded-3 overflow-hidden">
          <table className="table align-middle mb-0">
            <thead><tr><th>Request</th><th>Status</th><th>Submitted</th>
              <th><span className="visually-hidden">Actions</span></th></tr></thead>
            <tbody>{items.map(item => <tr key={item.requestId}>
              <td><strong>#{item.requestId} · {item.equipmentName}</strong>
                <small className="d-block text-secondary">{item.assetTag}</small></td>
              <td><RequestBadge status={item.status} /></td>
              <td><Timestamp value={item.submittedAt} /></td>
              <td className="text-end"><button className="btn btn-outline-secondary btn-sm" disabled={busy}
                aria-label={'Details for request ' + item.requestId} onClick={() => open(item.requestId)}>Details</button></td>
            </tr>)}</tbody>
          </table>
        </div>}
      </>}
  </>
}

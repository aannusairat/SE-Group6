import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Status, type Item } from './Equipment'
import { PageButtons, PageLoading, usePage } from './Pages'
import { Notice } from './Shared'

interface MaintenanceRequest {
  requestId: number
  version: number
  reviewCycle: number
  assetTag: string
  equipmentName: string
  equipmentStatus: Item['status']
  technicianName: string
  description: string
  status: 'Pending' | 'Approved' | 'Rejected'
  submittedAt: string
  respondedAt: string | null
  rejectionReason: string | null
  firstResponseSeconds?: number | null
}

interface DecisionEvent {
  activityId: number
  eventType: 'RequestApproved' | 'RequestRejected' | 'RequestReopened'
  actorName: string
  occurredAt: string
  reviewCycle: number
  reason: string | null
  responseSeconds: number | null
}

function requestText(value: FormDataEntryValue | null) {
  return String(value ?? '').replace(/^\p{White_Space}+|\p{White_Space}+$/gu, '')
}

function Timestamp({ value }: { value: string }) {
  return <time dateTime={value}>{new Date(value).toLocaleString()}</time>
}

function duration(seconds: number) {
  const minutes = Math.floor(seconds / 60)
  if (minutes < 1) return 'Less than 1 min'
  const parts = [[Math.floor(minutes / 1440), 'd'], [Math.floor(minutes / 60) % 24, 'h'], [minutes % 60, 'min']]
  return parts.filter(([value]) => value).map(([value, unit]) => value + ' ' + unit).join(' ')
}

const actions = {
  approve: { label: 'Approve', button: 'btn btn-success', saved: 'Request approved.', reason: '',
    note: 'The technician will see this decision.' },
  reject: { label: 'Reject', button: 'btn btn-danger', saved: 'Request rejected.', reason: 'Rejection reason',
    note: 'The technician will see this decision and the reason.' },
  reopen: { label: 'Reopen', button: 'btn btn-primary', saved: 'Request reopened for review.', reason: 'Reopening reason',
    note: 'The request returns to Pending for a new review. Its content and earlier decisions stay unchanged.' },
}

type Decision = { item: MaintenanceRequest; action: keyof typeof actions; reason?: string; error?: string }
type Refresh = { decision: Decision; outcome: 'saved' | 'conflict' | 'unknown' }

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
  const [error, setError] = useState(decision.error ?? '')
  const { item, action } = decision
  const { label, button, note, reason: reasonLabel } = actions[action]

  useEffect(() => {
    const element = dialog.current!
    element.showModal()
    return () => element.close()
  }, [])

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const reason = requestText(new FormData(event.currentTarget).get('reason'))
    if (reasonLabel && !reason) {
      setError('Enter a visible reason.')
      return
    }
    if (reason.length > 2000) {
      setError('Use at most 2,000 UTF-16 code units for the reason after trimming.')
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
      <p id="decision-warning">{note}</p>
      <Notice message={error} />
      {reasonLabel && <>
        <label htmlFor="reason" className="form-label">{reasonLabel}</label>
        <textarea id="reason" name="reason" className="form-control mb-3" required
          defaultValue={decision.reason}
          aria-invalid={!!error} aria-describedby="reason-hint" onChange={() => setError('')} />
        <p id="reason-hint" className="form-text">Up to 2,000 UTF-16 code units after trimming.</p>
      </>}
      <div className="d-flex flex-wrap gap-2">
        <button type="button" className="btn btn-outline-secondary"
          onClick={() => { dialog.current?.close(); cancel() }}>Cancel</button>
        <button type="submit" className={button}>{label}</button>
      </div>
    </form>
  </dialog>
}

function DecisionHistory({ requestId }: { requestId: number }) {
  const page = usePage<DecisionEvent>('requests/' + requestId + '/history')
  const labels = { RequestApproved: 'Approved', RequestRejected: 'Rejected', RequestReopened: 'Reopened' }
  return <section className="mt-4" aria-labelledby="history-title">
    <h2 className="h5" id="history-title">Decision history</h2>
    {!page.items ? <PageLoading error={page.error} retry={page.load} label="decision history" /> :
      !page.items.length ? <p>No decisions yet.</p> : <ol className="list-group">
        {page.items.map(entry => <li key={entry.activityId} className="list-group-item">
          <strong>{labels[entry.eventType]}</strong> · Review cycle {entry.reviewCycle}
          <div>By {entry.actorName} · <Timestamp value={entry.occurredAt} /></div>
          {entry.reason && <div style={{ whiteSpace: 'pre-wrap' }}>Reason: {entry.reason}</div>}
          {entry.responseSeconds !== null && <div>Response time: {duration(entry.responseSeconds)}</div>}
        </li>)}
      </ol>}
    <PageButtons {...page} />
  </section>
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
      {!open && <><dt>First response</dt><dd>{item.firstResponseSeconds == null ? 'Awaiting first response' : duration(item.firstResponseSeconds)}</dd></>}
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
      {review && !open && item.status !== 'Pending' && <button className="btn btn-primary"
        aria-label={'Reopen request ' + item.requestId} onClick={() => review({ item, action: 'reopen' })}>Reopen</button>}
    </div>
  </>
}

interface PendingSubmission {
  id: string
  fingerprint: string
}

function SubmissionForm({ submitted, back }: { submitted: (id: number) => void; back: () => void }) {
  const { request, user } = useAuth()
  const equipment = usePage<Pick<Item, 'equipmentId' | 'name' | 'assetTag'>>('equipment')
  const storageKey = 'mms:submission:' + user!.userId
  const [pending, setPending] = useState<PendingSubmission | null>(() => {
    try {
      const saved = sessionStorage.getItem(storageKey)
      if (!saved) return null
      const data = JSON.parse(saved)
      if (typeof data?.id === 'string' && typeof data.fingerprint === 'string') return data
    } catch {
      // Keep history available if storage is disabled or the saved entry is damaged.
    }
    return { id: '', fingerprint: '' }
  })
  const mounted = useRef(false)
  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])
  const [selected, setSelected] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  function clearPending(id: string) {
    try {
      const saved = sessionStorage.getItem(storageKey)
      if (id && saved && JSON.parse(saved).id !== id) return false
      sessionStorage.removeItem(storageKey)
      setPending(null)
      return true
    } catch {
      setError('Unable to clear the saved submission. Check your browser storage and request history.')
      return false
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const fields = new FormData(event.currentTarget)
    const description = requestText(fields.get('description'))
    const equipmentId = Number(selected)
    if (!description || description.length > 2000) {
      setError('Enter a visible description of up to 2,000 UTF-16 code units after trimming.')
      return
    }

    setBusy(true)
    setError('')
    let attempt: PendingSubmission | undefined
    try {
      // Retain a payload fingerprint and UUID across reloads without storing the request text.
      const bytes = new TextEncoder().encode(JSON.stringify([equipmentId, description]))
      const digest = await crypto.subtle.digest('SHA-256', bytes)
      const fingerprint = Array.from(new Uint8Array(digest)).join(',')
      if (pending && pending.fingerprint !== fingerprint) {
        setError('Re-enter the original equipment and description, or check your history before starting a new request.')
        return
      }
      if (!mounted.current) return
      attempt = pending ?? { id: crypto.randomUUID(), fingerprint }
      try {
        sessionStorage.setItem(storageKey, JSON.stringify(attempt))
      } catch {
        setError('Enable browser storage to retain the submission ID before sending.')
        return
      }
      setPending(attempt)
      const result = await request<{ requestId: number }>('requests', 'POST',
        { equipmentId, description, submissionId: attempt.id })
      if (mounted.current && clearPending(attempt.id)) submitted(result.requestId)
    } catch (error) {
      if (!mounted.current) return
      if (!attempt) {
        setError('Cannot prepare a safe submission. Check browser storage and try again.')
      } else if (!pending && error instanceof ApiError && [400, 403, 404, 429].includes(error.status)) {
        if (clearPending(attempt.id)) setError(errorMessage(error))
      } else {
        setError(error instanceof ApiError ? error.message : 'Submission unconfirmed. Retry the same request.')
      }
    } finally {
      setBusy(false)
    }
  }

  return <form onSubmit={submit}>
    <Notice message={error} />
    {pending && <p role="status">{pending.id
      ? 'A submission is awaiting confirmation. Retry with the same equipment and description.'
      : 'Cannot read the saved submission. Check browser storage and request history.'}</p>}
    <fieldset disabled={busy}>
      {!equipment.items ? <PageLoading label="equipment" error={equipment.error} retry={equipment.load} /> :
        <><label className="form-label" htmlFor="equipmentId">Equipment</label>
          <select id="equipmentId" name="equipmentId" className="form-select mb-3" required value={selected}
            onChange={event => setSelected(event.target.value)}>
            <option value="">Select equipment</option>
            {equipment.items.map(item => <option key={item.equipmentId} value={item.equipmentId}>
              {item.assetTag} · {item.name}
            </option>)}
          </select>
          {!equipment.items.length && <p>Register equipment before submitting a request.</p>}
        </>}
      <PageButtons {...equipment} load={page => { setSelected(''); equipment.load(page) }} />
      <label className="form-label" htmlFor="description">Description</label>
      <textarea id="description" name="description" className="form-control mb-3" required />
      <button type="submit" disabled={!selected || pending?.id === ''} className="btn btn-primary">
        {pending ? 'Retry submission' : 'Submit request'}
      </button>
      {pending && <button type="button" className="btn btn-outline-secondary ms-2"
        onClick={() => {
          if (window.confirm('The previous request may already be saved. Start a genuinely new submission?')
            && clearPending(pending.id)) setError('')
        }}>Start new request</button>}
      <div><button type="button" className="btn btn-outline-secondary mt-3" onClick={back}>Back to requests</button></div>
    </fieldset>
  </form>
}

export function Requests({ technician }: { technician: boolean }) {
  const { request } = useAuth()
  const page = usePage<MaintenanceRequest>('requests')
  const items = page.items
  const [selected, setSelected] = useState<MaintenanceRequest>()
  const [creating, setCreating] = useState(false)
  const [busy, setBusy] = useState(false)
  const [decision, setDecision] = useState<Decision>()
  const [refreshRequired, setRefreshRequired] = useState<Refresh>()
  const [refreshError, setRefreshError] = useState('')
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')
  const heading = useRef<HTMLHeadingElement>(null)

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

  function submitted(id: number) {
    setCreating(false)
    setMessage('Maintenance request #' + id + ' submitted.')
    page.load(1)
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
      const expected = { expectedVersion: item.version, expectedCycle: item.reviewCycle }
      const body = action === 'approve' ? expected : action === 'reject' ? { ...expected, reason }
        : { ...expected, reason, confirmed: true }
      await request<void>(path + '/' + action, 'POST', body)
      setMessage(actions[action].saved)
    } catch (error) {
      if (error instanceof ApiError && error.status === 409 && error.type !== 'urn:mms:server-clock') {
        outcome = 'conflict'
        setError('The request changed. Check the latest saved status and decision history.')
      } else if (error instanceof ApiError && error.status < 500 && error.status !== 408) {
        // Return a correctable refusal to the dialog with the typed reason.
        if ([400, 409, 429].includes(error.status)) setDecision({ item, action, reason, error: errorMessage(error) })
        else setError(errorMessage(error))
        setBusy(false)
        return
      } else {
        outcome = 'unknown'
        setError('Outcome unconfirmed.')
      }
    }
    await refreshDecision({ decision: { item, action, reason }, outcome })
  }

  async function refreshDecision(refresh: Refresh) {
    setBusy(true)
    setRefreshRequired(refresh)
    setRefreshError('')
    const { decision } = refresh
    const id = decision.item.requestId
    try {
      const updated = await request<MaintenanceRequest>('requests/' + id)
      if (selected) setSelected(updated)
      else document.getElementById('request-' + id)?.focus()
      page.replace(item => item.requestId === updated.requestId, updated)
      setRefreshRequired(undefined)
      if (refresh.outcome === 'unknown') {
        setError('')
        // An unchanged version proves that no action was saved when this read ran.
        if (updated.version === decision.item.version) setDecision({ ...decision, item: updated,
          error: 'This action was not saved. The request is still ' + updated.status + '. Try again or cancel.' })
        else setMessage('Latest saved status: ' + updated.status + '. Check the decision history to see who made the change.')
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
    {decision && <DecisionDialog decision={decision} confirm={review}
      cancel={() => setDecision(current => current === decision ? undefined : current)} />}
    {refreshRequired && !busy && <button autoFocus className="btn btn-primary mb-3"
      onClick={() => refreshDecision(refreshRequired)}>Retry refresh</button>}
    {creating || selected ? <section className="editor border rounded-3 p-4">
      <fieldset disabled={busy || !!refreshRequired}>
        {creating ? <SubmissionForm submitted={submitted} back={back} /> : selected && <>
          <RequestDetails item={selected} review={technician ? undefined : setDecision} />
          <DecisionHistory key={selected.requestId + '-' + selected.version} requestId={selected.requestId} />
          <button className="btn btn-outline-secondary mt-3" onClick={back}>Back to requests</button>
        </>}
      </fieldset>
    </section> : <>
        {technician && <button className="btn btn-primary mb-3" disabled={busy}
          onClick={() => { setCreating(true); setMessage(''); setError('') }}>Submit maintenance request</button>}
        {!items ? <PageLoading error={page.error} retry={page.load} label="requests" /> :
        !items.length ? <p>No maintenance requests.</p> : !technician ?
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
        <PageButtons {...page} disabled={busy || !!refreshRequired} />
      </>}
  </>
}

import { useCallback, useRef, useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import type { EquipmentStatus } from './Equipment'
import { ListBody, ListPanel, RecordPage, useCounts, usePage, useRecord } from './Pages'
import { useListState, useMounted, useRouter, useUnsaved } from './router'
import { Button, IconButton, LinkButton } from './ui/Button'
import { DataTable, Facts, FilterSelect, Metrics, focusHeading, PageHeader, Pagination, Panel, SearchField } from './ui/Data'
import { ConfirmDialog } from './ui/Dialog'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { Combobox, TextField, useForm, type Option } from './ui/Form'
import { AssetTag, DateTime, duration, RecordId, StatusBadge, StatusMark, statusLabel, UserText } from './ui/Format'
import { text, trimText } from './ui/validate'

const statuses = ['Pending', 'Approved', 'Rejected'] as const

interface MaintenanceRequest {
  requestId: number
  version: number
  reviewCycle: number
  assetTag: string
  equipmentName: string
  equipmentStatus: EquipmentStatus
  technicianName: string
  description: string
  status: typeof statuses[number]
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

interface Counts { total: number; pending: number; approved: number; rejected: number }

const actions = {
  approve: { label: 'Approve', saved: 'approved', reason: '', note: 'The technician will see this decision.' },
  reject: { label: 'Reject', saved: 'rejected', reason: 'Rejection reason', note: 'The technician will see this decision and the reason.' },
  reopen: { label: 'Reopen', saved: 'reopened for review', reason: 'Reopening reason',
    note: 'The request returns to Pending for a new review. Its content and earlier decisions stay unchanged.' },
}

type Action = keyof typeof actions
interface Decision { item: MaintenanceRequest; action: Action; reason?: string; error?: string }
interface Refresh { decision: Decision; outcome: 'saved' | 'conflict' | 'unknown' }

function DecisionDialog({ decision, busy, cancel, confirm }: {
  decision: Decision
  busy: boolean
  cancel: () => void
  confirm: (reason: string) => void
}) {
  const { item, action } = decision
  const { label, note, reason } = actions[action]
  const form = useForm({ reason: decision.reason ?? '' }, {
    reason: reason ? text('a reason', 2000, { required: true, multiline: true }) : undefined,
  })

  return <ConfirmDialog title={<>{label} request <RecordId>{item.requestId}</RecordId>?</>} confirm={label} danger={action === 'reject'}
    busy={busy} error={decision.error} onCancel={cancel} onConfirm={() => { if (form.validate()) confirm(trimText(form.values.reason)) }}>
    <p><AssetTag>{item.assetTag}</AssetTag> <UserText>{item.equipmentName}</UserText></p>
    <p>{note}</p>
    {reason && <TextField {...form.field('reason')} label={reason} rows={4} limit={2000} />}
  </ConfirmDialog>
}

// Runs one decision at a time and always reads the saved request back before allowing another.
function useReview(updated: (item: MaintenanceRequest) => void) {
  const { request } = useAuth()
  const toast = useToast()
  const [decision, setDecision] = useState<Decision>()
  const [busy, setBusy] = useState(false)
  const [pendingRefresh, setPendingRefresh] = useState<Refresh>()
  const [error, setError] = useState('')
  const [refreshError, setRefreshError] = useState('')
  const locked = busy || !!pendingRefresh

  function start(item: MaintenanceRequest, action: Action) {
    if (locked) return
    setError('')
    setDecision({ item, action })
  }

  async function review(reason: string) {
    if (!decision || locked) return
    const { item, action } = decision
    setBusy(true)
    setError('')
    let outcome: Refresh['outcome'] = 'saved'
    try {
      const expected = { expectedVersion: item.version, expectedCycle: item.reviewCycle }
      const body = action === 'approve' ? expected : action === 'reject' ? { ...expected, reason } : { ...expected, reason, confirmed: true }
      await request<void>('requests/' + item.requestId + '/' + action, 'POST', body)
      toast('Request #' + item.requestId + ' ' + actions[action].saved + '.')
    } catch (error) {
      if (error instanceof ApiError && error.status === 409 && error.type !== 'urn:mms:server-clock') {
        outcome = 'conflict'
        setError('The request changed. Check its latest status and decision history.')
      } else if (error instanceof ApiError && error.status < 500 && error.status !== 408) {
        // Keep the dialog open for a refusal the user can correct. The typed reason stays.
        if ([400, 409, 429].includes(error.status)) setDecision({ item, action, reason, error: errorMessage(error) })
        else {
          setDecision(undefined)
          setError(errorMessage(error))
        }
        setBusy(false)
        return
      } else {
        outcome = 'unknown'
        setError('The outcome is not confirmed yet.')
      }
    }
    setDecision(undefined)
    await refresh({ decision: { item, action, reason }, outcome })
  }

  async function refresh(next: Refresh) {
    setBusy(true)
    setPendingRefresh(next)
    setRefreshError('')
    const { decision, outcome } = next
    try {
      const latest = await request<MaintenanceRequest>('requests/' + decision.item.requestId)
      setPendingRefresh(undefined)
      if (outcome === 'unknown') {
        setError('')
        // An unchanged version proves that no action was saved when this read ran.
        if (latest.version === decision.item.version) setDecision({ ...decision, item: latest,
          error: 'This action was not saved. The request is still ' + latest.status + '. Try again or cancel.' })
        else toast('Latest saved status: ' + latest.status + '. The decision history shows who made the change.', 'info')
      }
      updated(latest)
    } catch (error) {
      setRefreshError('Refresh failed. Check the saved decision before continuing. ' + errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return {
    start, locked,
    feedback: <>
      <Notice>{error}</Notice>
      {pendingRefresh && refreshError && <Notice action={<Button small icon="refresh" busy={busy} onClick={() => refresh(pendingRefresh)}>Retry refresh</Button>}>
        {refreshError}
      </Notice>}
      {decision && <DecisionDialog key={decision.item.requestId + decision.action} decision={decision} busy={busy}
        cancel={() => setDecision(undefined)} confirm={review} />}
    </>,
  }
}

function RequestList({ technician }: { technician: boolean }) {
  const list = useListState()
  const search = list.get('search')
  const status = statuses.find(value => value === list.get('status')) ?? ''
  const page = usePage<MaintenanceRequest>('requests', { page: list.page, pageSize: list.pageSize, search, status }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('requests/summary')
  const results = useRef<HTMLElement>(null)
  const { start, locked, feedback } = useReview(() => {
    page.reload()
    reload()
    // The decided row may leave the filtered list, so keep the focus on the list itself.
    results.current?.focus()
  })
  const clear = () => list.clear('search', 'status')

  return <>
    <PageHeader title={technician ? 'My maintenance requests' : 'Maintenance requests'}
      actions={technician && <LinkButton kind="primary" icon="plus" href="#requests/new">Submit request</LinkButton>} />
    {feedback}
    <Metrics label="Requests by status" active={status} error={error} retry={reload} onSelect={value => list.change({ status: value })} items={[
      { key: '', label: technician ? 'All my requests' : 'All requests', value: counts?.total },
      { key: 'Pending', label: 'Pending', value: counts?.pending, tone: 'caution' },
      { key: 'Approved', label: 'Approved', value: counts?.approved, tone: 'good' },
      { key: 'Rejected', label: 'Rejected', value: counts?.rejected, tone: 'danger' },
    ]} />
    <ListPanel label="Request list" ref={results}>
      <div className="toolbar">
        <SearchField label="Search requests" placeholder={technician ? 'Equipment or description' : 'Equipment, technician or description'}
          value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Status" value={status} options={[['', 'All statuses'], ...statuses.map(value => [value, statusLabel(value)] as const)]}
          onChange={value => list.change({ status: value })} />
        {(search || status) && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      <ListBody label="requests" page={page} empty={search || status
        ? <EmptyState title="No requests match" action={<Button onClick={clear}>Clear filters</Button>}>
          {search ? technician ? 'Try another equipment name, tag or description.' : 'Try another equipment name, tag, technician or description.' : 'No request has this status right now.'}
        </EmptyState>
        : <EmptyState title="No maintenance requests yet" action={technician && <LinkButton kind="primary" icon="plus" href="#requests/new">Submit request</LinkButton>}>
          {technician ? 'Report a problem with any registered equipment and follow the decision here.' : 'Requests appear here when technicians submit them.'}
        </EmptyState>}>
        <DataTable caption="Maintenance requests" rows={page.items ?? []} busy={page.busy} rowKey={item => item.requestId} columns={[
          { header: 'Request', kind: 'title', width: '32%', cell: item => <>
            <a className="row-title" href={'#requests/' + item.requestId} aria-label={'Request ' + item.requestId}><RecordId>{item.requestId}</RecordId></a>
            <span className="row-note clamp" dir="auto">{item.description}</span>
          </> },
          { header: 'Equipment', cell: item => <span><AssetTag>{item.assetTag}</AssetTag><span className="row-note"><UserText>{item.equipmentName}</UserText></span></span> },
          { header: 'Submitted', width: '11.5rem', cell: item => technician ? <DateTime value={item.submittedAt} />
            : <span><UserText>{item.technicianName}</UserText><span className="row-note"><DateTime value={item.submittedAt} /></span></span> },
          { header: 'Status', width: '7.75rem', cell: item => <StatusBadge status={item.status} /> },
          { header: 'Actions', kind: 'actions', width: technician ? '7rem' : '12.5rem', cell: item => <span className="row-actions">
            {!technician && item.status === 'Pending' && <>
              <IconButton icon="check" className="approve" label={'Approve request ' + item.requestId} disabled={locked} onClick={() => start(item, 'approve')} />
              <IconButton icon="close" className="reject" label={'Reject request ' + item.requestId} disabled={locked} onClick={() => start(item, 'reject')} />
            </>}
            <LinkButton small kind="quiet" icon="eye" href={'#requests/' + item.requestId} label={'Details for request ' + item.requestId}>Details</LinkButton>
          </span> },
        ]} />
        <Pagination label="Request" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
  </>
}

const outcomes = {
  RequestApproved: ['Approved', 'good', 'check'], RequestRejected: ['Rejected', 'danger', 'close'], RequestReopened: ['Reopened', 'caution', 'reopen'],
} as const

function DecisionHistory({ item }: { item: MaintenanceRequest }) {
  const [number, setNumber] = useState(1)
  const page = usePage<DecisionEvent>('requests/' + item.requestId + '/history', { page: number, pageSize: 10 }, setNumber)
  return <Panel title="Decision history">
    <ListBody label="decision history" page={{ ...page, items: page.items && [item, ...page.items] }} empty={null}>
      <ol className="timeline" aria-busy={page.busy}>
        {number === 1 && <li>
          <StatusMark tone="quiet" icon="requests" />
          <h3>Submitted</h3>
          <p>By <UserText>{item.technicianName}</UserText>, <DateTime value={item.submittedAt} /></p>
        </li>}
        {page.items?.map(entry => {
          const [label, tone, icon] = outcomes[entry.eventType]
          return <li key={entry.activityId}>
            <StatusMark tone={tone} icon={icon} />
            <h3>{label}</h3>
            <p>By <UserText>{entry.actorName}</UserText>, <DateTime value={entry.occurredAt} /></p>
            <p>Review cycle {entry.reviewCycle}{entry.responseSeconds !== null && <>, answered in {duration(entry.responseSeconds).toLowerCase()}</>}</p>
            {entry.reason && <UserText block>{entry.reason}</UserText>}
          </li>
        })}
        {item.status === 'Pending' && number * 10 >= page.total && <li>
          <StatusMark tone="caution" icon="clock" />
          <h3>Waiting for review</h3>
          <p>Review cycle {item.reviewCycle}</p>
        </li>}
      </ol>
    </ListBody>
    {page.total > 10 && <Pagination label="Decision history" page={number} pageSize={10} total={page.total} onPage={setNumber} />}
  </Panel>
}

function RequestDetails({ item, technician, back, updated }: {
  item: MaintenanceRequest
  technician: boolean
  back: { href: string; label: string }
  updated: (item: MaintenanceRequest) => void
}) {
  const { start, locked, feedback } = useReview(item => {
    updated(item)
    // The used button is gone, so continue from the top of the updated page.
    focusHeading()
  })
  const choices: Action[] = technician ? [] : item.status === 'Pending' ? ['reject', 'approve'] : ['reopen']
  return <>
    <PageHeader back={back} title={<>Request <RecordId>{item.requestId}</RecordId></>} status={<StatusBadge status={item.status} />}
      actions={choices.length > 0 && choices.map(action => <Button key={action} disabled={locked} onClick={() => start(item, action)}
        kind={action === 'approve' ? 'primary' : 'secondary'} icon={action === 'approve' ? 'check' : action === 'reject' ? 'close' : 'reopen'}
        aria-label={actions[action].label + ' request ' + item.requestId}>{actions[action].label}</Button>)} />
    {feedback}
    <div className="columns">
      <div>
        <Panel title="Problem"><UserText block>{item.description}</UserText></Panel>
        {item.rejectionReason && <Panel title="Rejection reason"><UserText block>{item.rejectionReason}</UserText></Panel>}
        <Panel title="Request">
          <Facts items={[
            ['Equipment', <UserText>{item.equipmentName}</UserText>],
            ['Asset tag', <AssetTag>{item.assetTag}</AssetTag>],
            ['Equipment status', <StatusBadge status={item.equipmentStatus} />],
            ['Submitted by', <UserText>{item.technicianName}</UserText>],
            ['Submitted', <DateTime value={item.submittedAt} />],
            ['Responded', <DateTime value={item.respondedAt} empty="Not yet" />],
            ['First response time', item.firstResponseSeconds == null ? <DateTime value={null} empty="Waiting for the first response" /> : duration(item.firstResponseSeconds)],
            ['Review cycle', item.reviewCycle],
          ]} />
        </Panel>
      </div>
      <DecisionHistory key={item.version} item={item} />
    </div>
  </>
}

interface PendingSubmission {
  id: string
  fingerprint: string
}

function SubmissionForm({ back }: { back: { href: string; label: string } }) {
  const { request, user } = useAuth()
  const { navigate } = useRouter()
  const toast = useToast()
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
  const mounted = useMounted()
  const [picked, setPicked] = useState<Option>()
  const [restarting, setRestarting] = useState(false)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const form = useForm({ equipment: '', description: '' }, {
    equipment: () => picked ? '' : 'Choose equipment from the list.',
    description: text('a description', 2000, { required: true, multiline: true }),
  })
  useUnsaved(form.dirty)
  const equipmentField = form.field('equipment')

  const loadEquipment = useCallback(async (search: string, signal: AbortSignal) => {
    const page = await request<{ items: { equipmentId: number; assetTag: string; name: string; location: string | null }[]; totalCount: number }>(
      'equipment/options?' + new URLSearchParams({ search, pageSize: '20' }), 'GET', undefined, signal)
    return { total: page.totalCount, options: page.items.map(item => ({ key: String(item.equipmentId), text: item.name,
      detail: <span><AssetTag>{item.assetTag}</AssetTag></span> })) }
  }, [request])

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

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (pending?.id === '' || !form.validate()) return
    const description = trimText(form.values.description)
    const target = Number(picked?.key)

    setBusy(true)
    let attempt: PendingSubmission | undefined
    try {
      // Retain a payload fingerprint and UUID across reloads without storing the request text.
      const bytes = new TextEncoder().encode(JSON.stringify([target, description]))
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
        { equipmentId: target, description, submissionId: attempt.id })
      if (mounted.current && clearPending(attempt.id)) {
        toast('Request #' + result.requestId + ' submitted.')
        navigate('requests/' + result.requestId, { saved: true, replace: true })
      }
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

  return <>
    <PageHeader title="Submit maintenance request" back={back} />
    <Notice>{error}</Notice>
    {pending && <Notice tone="caution" action={!busy && <Button small onClick={() => setRestarting(true)}>Start new request</Button>}>
      {pending.id ? 'A submission is awaiting confirmation. Retry with the same equipment and description.'
        : 'Cannot read the saved submission. Check browser storage and request history.'}
    </Notice>}
    <form className="form panel" noValidate onSubmit={submit}>
      <fieldset disabled={busy}>
        <div className="fields">
          <Combobox {...equipmentField} wide label="Equipment" load={loadEquipment} placeholder="Search by name or asset tag"
            hint={picked ? <>Selected: {picked.detail}</> : 'Choose the machine that needs attention.'}
            onChange={value => { setPicked(undefined); equipmentField.onChange(value) }}
            onPick={option => { setPicked(option); form.accept('equipment', option.text) }}
            onBlur={undefined} />
          <TextField {...form.field('description')} label="Description" rows={6} limit={2000}
            hint="Say what happens, when it started and whether the machine is safe to use." />
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={pending?.id === ''}>{pending ? 'Retry submission' : 'Submit request'}</Button>
          <Button onClick={() => navigate(back.href)}>Cancel</Button>
        </div>
      </fieldset>
    </form>
    {restarting && pending && <ConfirmDialog title="Start a new request?" confirm="Start new request" onCancel={() => setRestarting(false)}
      onConfirm={() => { setRestarting(false); if (clearPending(pending.id)) setError('') }}>
      <p>The previous request may already be saved. Check your request list first, so the same problem is not reported twice.</p>
    </ConfirmDialog>}
  </>
}

function RequestRecord({ id, technician }: { id: string; technician: boolean }) {
  const source = useRecord<MaintenanceRequest>('requests', id)
  const { listHref } = useRouter()
  const back = { href: listHref('requests'), label: technician ? 'My maintenance requests' : 'Maintenance requests' }
  return <RecordPage source={source} title="Request details" name="request" back={back}>
    {item => <RequestDetails item={item} technician={technician} back={back} updated={source.setRecord} />}
  </RecordPage>
}

export function Requests() {
  const technician = useAuth().user?.role === 'Technician'
  const { path, listHref } = useRouter()
  const id = path[1]
  if (!id) return <RequestList technician={technician} />
  if (id === 'new') return technician ? <SubmissionForm back={{ href: listHref('requests'), label: 'My maintenance requests' }} /> : <>
    <PageHeader title="No access to this page" back={{ href: listHref('requests'), label: 'Maintenance requests' }} />
    <Notice>Only technicians can submit maintenance requests.</Notice>
  </>
  return <RequestRecord id={id} technician={technician} />
}

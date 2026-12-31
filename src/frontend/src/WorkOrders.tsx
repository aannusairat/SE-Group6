import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { errorMessage } from './api'
import { useAuth, useKeepDraft, useKeptDraft } from './Auth'
import { useCommands, type Command, type DialogProps, type Outcome } from './Commands'
import type { EquipmentStatus } from './Equipment'
import { ListBody, ListPanel, RecordPage, useCounts, usePage, useRecord, useRowAction } from './Pages'
import { useListState, useMounted, useRouter, useUnsaved } from './router'
import { Button, LinkButton } from './ui/Button'
import { DataTable, Facts, FilterSelect, Metrics, focusHeading, PageHeader, Pagination, Panel, SearchField, showRefusal, type Back } from './ui/Data'
import { ConfirmDialog } from './ui/Dialog'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { SelectField, TextField, useForm } from './ui/Form'
import { Icon } from './ui/Icon'
import { AssetTag, CalendarDate, DateTime, currency, duration, Money, Priority, RecordId, StatusBadge, StatusMark, statusGroup, statusLabel, UserText } from './ui/Format'
import { cost, text, trimText } from './ui/validate'

const statuses = ['Assigned', 'InProgress', 'Completed', 'Reviewed'] as const
const priorities = ['High', 'Medium', 'Low'] as const
const currentTask = 'Current schedule task. The original was not recorded.'

interface OrderSummary {
  workOrderId: number
  version: number
  assetTag: string
  equipmentName: string
  source: 'Corrective' | 'Preventive'
  // The reported problem, or the scheduled task saved with the order.
  description: string
  // An older order without a saved task. The description is then the current text of its schedule.
  originalTaskMissing: boolean
  technicianName: string
  priority: typeof priorities[number]
  status: typeof statuses[number]
  createdAt: string
}

interface Order extends OrderSummary {
  requestId: number | null
  scheduleId: number | null
  scheduledDueDate: string | null
  equipmentId: number
  equipmentLocation: string | null
  equipmentStatus: EquipmentStatus
  assignedTo: number
  createdByName: string
  startedAt: string | null
  completedAt: string | null
  reviewedAt: string | null
  reviewedByName: string | null
  maintenanceDescription: string | null
  otherCost: number | null
  downtimeStart: string | null
  downtimeEnd: string | null
  downtimeSeconds: number | null
  usedParts: UsedPart[]
  partsCost: number | null
  totalCost: number | null
}

interface UsedPart { sparePartId: number; name: string; quantity: number; unitPrice: number | null; lineCost: number | null }

interface Counts { total: number; assigned: number; inProgress: number; completed: number; reviewed: number }

const options = (names: readonly string[]) => names.map(name => [name, name] as const)

const downtime = (seconds: number | null) => !seconds ? 'None' : duration(seconds)

// Names can repeat, so each choice also shows the user ID.
function TechnicianField({ field, attempt, exclude }: {
  field: ReturnType<ReturnType<typeof useForm>['field']>
  attempt: object
  exclude?: number
}) {
  const { request } = useAuth()
  const [state, setState] = useState<{ items?: { userId: number; fullName: string }[]; failed?: string }>({})
  const [retries, setRetries] = useState(0)
  const choice = useRef(field)
  choice.current = field

  // A refused choice means that the list is out of date, so every new attempt loads it again.
  useEffect(() => {
    const controller = new AbortController()
    request<{ userId: number; fullName: string }[]>('work-orders/technicians', 'GET', undefined, controller.signal)
      .then(found => {
        if (controller.signal.aborted) return
        const items = found.filter(item => item.userId !== exclude)
        setState({ items })
        const { value, onChange } = choice.current
        if (value && !items.some(item => String(item.userId) === value)) onChange('')
      })
      .catch(error => { if (!controller.signal.aborted) setState({ failed: errorMessage(error) }) })
    return () => controller.abort()
  }, [request, exclude, attempt, retries])

  const { items, failed } = state
  return <SelectField {...field} label="Technician"
    hint={failed ? <>{failed} <button type="button" className="text-button" onClick={() => { setState({}); setRetries(retries + 1) }}>Try again</button></>
      : !items ? 'Loading technicians…' : items.length ? undefined : 'No other active technician is available.'}
    options={[['', 'Choose a technician'], ...(items ?? []).map(item => [String(item.userId), item.fullName + ' (#' + item.userId + ')'] as const)]} />
}

const chooseTechnician = (value: string) => value ? '' : 'Choose a technician.'

export function CreateOrderDialog({ title, note, assetTag, equipmentName, attempt, draft, busy, error, onCancel, onConfirm }: DialogProps & {
  title: ReactNode
  note: ReactNode
  assetTag: string
  equipmentName: string
}) {
  const form = useForm({ technicianId: draft.technicianId ?? '', priority: draft.priority ?? 'Medium' }, { technicianId: chooseTechnician })
  return <ConfirmDialog title={title} confirm="Create work order"
    busy={busy} error={error} onCancel={onCancel} onConfirm={() => { if (form.validate()) onConfirm(form.values) }}>
    <p><AssetTag>{assetTag}</AssetTag> <UserText>{equipmentName}</UserText></p>
    <p>{note}</p>
    <TechnicianField field={form.field('technicianId')} attempt={attempt} />
    <SelectField {...form.field('priority')} label="Priority" options={options(priorities)} />
  </ConfirmDialog>
}

function ReassignDialog({ item, attempt, draft, busy, error, onCancel, onConfirm }: DialogProps & { item: Order }) {
  const form = useForm({ technicianId: draft.technicianId ?? '', reason: draft.reason ?? '' }, {
    technicianId: chooseTechnician, reason: text('a reason', 2000, { required: true, multiline: true }),
  })
  return <ConfirmDialog title={<>Reassign work order <RecordId>{item.workOrderId}</RecordId>?</>} confirm="Reassign" busy={busy} error={error}
    onCancel={onCancel} onConfirm={() => { if (form.validate()) onConfirm({ ...form.values, reason: trimText(form.values.reason) }) }}>
    <p><UserText>{item.technicianName}</UserText> loses access at once. The status, times and priority stay unchanged.</p>
    <TechnicianField field={form.field('technicianId')} attempt={attempt} exclude={item.assignedTo} />
    <TextField {...form.field('reason')} label="Reason" rows={4} limit={2000} hint="Stored permanently with both technicians." />
  </ConfirmDialog>
}

function useOrderCommands(updated: (latest: Order, outcome: Outcome) => void, gone?: () => void) {
  return useCommands<OrderSummary, Order>({
    record: item => 'work-orders/' + item.workOrderId,
    changed: 'The work order changed. Check its latest status and technician.',
    unsaved: latest => 'The work order is still ' + statusLabel(latest.status).toLowerCase() + '.',
    resolved: latest => 'Latest saved status: ' + statusLabel(latest.status) + '. Check the progress before continuing.',
    missing: 'This work order is no longer available to you. A supervisor may have reassigned it.',
    gone,
    updated,
  })
}

const startWork = (item: OrderSummary): Command<OrderSummary> => ({
  item, path: 'work-orders/' + item.workOrderId + '/start', body: () => ({ expectedVersion: item.version }),
  saved: 'Work order #' + item.workOrderId + ' started.',
  dialog: ({ busy, error, onCancel, onConfirm }) => <ConfirmDialog title={<>Start work order <RecordId>{item.workOrderId}</RecordId>?</>}
    confirm="Start work" busy={busy} error={error} onCancel={onCancel} onConfirm={() => onConfirm({})}>
    <p><AssetTag>{item.assetTag}</AssetTag> <UserText>{item.equipmentName}</UserText></p>
    <p>MMS records the current time as the start of your work.</p>
  </ConfirmDialog>,
})

function OrderList({ technician }: { technician: boolean }) {
  const list = useListState()
  const search = list.get('search')
  const status = statuses.find(value => value === list.get('status')) ?? ''
  const priority = priorities.find(value => value === list.get('priority')) ?? ''
  const page = usePage<OrderSummary>('work-orders', { page: list.page, pageSize: list.pageSize, search, status, priority }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('work-orders/summary')
  const row = useRowAction(page.reload, reload)
  const { start, locked, feedback } = useOrderCommands((_, outcome) => row.done(outcome), () => row.done('conflict'))
  const filtered = !!(search || status || priority)
  const clear = () => list.clear('search', 'status', 'priority')

  return <>
    <PageHeader title={technician ? 'My work orders' : 'Work orders'} />
    {feedback}
    <Metrics label="Work orders by status" active={status} error={error} retry={reload} onSelect={value => list.change({ status: value })} items={[
      { key: '', label: technician ? 'All my work orders' : 'All work orders', value: counts?.total },
      { key: 'Assigned', label: 'Assigned', value: counts?.assigned, tone: 'quiet' },
      { key: 'InProgress', label: 'In progress', value: counts?.inProgress, tone: 'caution' },
      { key: 'Completed', label: statusGroup('Completed'), value: counts?.completed, tone: 'good' },
      { key: 'Reviewed', label: 'Reviewed', value: counts?.reviewed, tone: 'quiet' },
    ]} />
    <ListPanel label="Work order list" ref={row.list}>
      <div className="toolbar">
        <SearchField label="Search work orders" placeholder={technician ? 'Equipment, problem or task' : 'Equipment, technician, problem or task'}
          value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Status" value={status} options={[['', 'All statuses'], ...statuses.map(value => [value, statusGroup(value)] as const)]}
          onChange={value => list.change({ status: value })} />
        <FilterSelect label="Priority" value={priority} options={[['', 'All priorities'], ...options(priorities)]}
          onChange={value => list.change({ priority: value })} />
        {filtered && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      <ListBody label="work orders" page={page} empty={filtered
        ? <EmptyState title="No work orders match" action={<Button onClick={clear}>Clear filters</Button>}>
          Try another search, status or priority.
        </EmptyState>
        : <EmptyState title="No work orders yet" action={!technician && <LinkButton href="#requests?status=Approved">View approved requests</LinkButton>}>
          {technician ? 'Work orders appear here when a supervisor assigns them to you.' : 'Create a work order from an approved maintenance request or a preventive schedule.'}
        </EmptyState>}>
        <DataTable caption="Work orders" rows={page.items ?? []} busy={page.busy} rowKey={item => item.workOrderId} columns={[
          { header: 'Work order', kind: 'title', cell: item => <>
            <a className="row-title" href={'#work-orders/' + item.workOrderId} aria-label={'Work order ' + item.workOrderId}><RecordId>{item.workOrderId}</RecordId></a>
            {' '}<span className="row-source">{item.source}</span>
            {item.originalTaskMissing && <span className="row-note">{currentTask}</span>}
            <span className="row-note clamp" dir="auto">{item.description}</span>
          </> },
          { header: 'Equipment', width: '18%', cell: item => <span><AssetTag>{item.assetTag}</AssetTag><span className="row-note"><UserText>{item.equipmentName}</UserText></span></span> },
          { header: technician ? 'Created' : 'Technician', width: technician ? '10rem' : '11.5rem', cell: item => technician ? <DateTime value={item.createdAt} />
            : <span><UserText>{item.technicianName}</UserText><span className="row-note"><DateTime value={item.createdAt} /></span></span> },
          { header: 'Priority', width: '5.5rem', cell: item => <Priority>{item.priority}</Priority> },
          { header: 'Status', width: '8rem', cell: item => <StatusBadge status={item.status} /> },
          { header: 'Actions', kind: 'actions', width: technician ? '13.75rem' : '7rem', cell: item => <span className="row-actions">
            {technician && item.status === 'Assigned' && <Button small kind="quiet" icon="wrench" aria-label={'Start work order ' + item.workOrderId}
              disabled={locked} onClick={() => start(startWork(item))}>Start</Button>}
            {technician && item.status === 'InProgress' && <LinkButton small kind="quiet" icon="check" label={'Complete work order ' + item.workOrderId}
              href={'#work-orders/' + item.workOrderId + '/complete'}>Complete</LinkButton>}
            <LinkButton small kind="quiet" icon="eye" href={'#work-orders/' + item.workOrderId} label={'Details for work order ' + item.workOrderId}>Details</LinkButton>
          </span> },
        ]} />
        <Pagination label="Work order" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
  </>
}

function Progress({ item }: { item: Order }) {
  const waiting = { Assigned: 'Waiting for the technician to start', InProgress: 'Work in progress', Completed: 'Waiting for supervisor review', Reviewed: '' }[item.status]
  return <Panel title="Progress">
    <ol className="timeline">
      <li>
        <StatusMark tone="quiet" icon="requests" />
        <h3>Created</h3>
        <p>By <UserText>{item.createdByName}</UserText>, <DateTime value={item.createdAt} /></p>
      </li>
      {item.startedAt && <li>
        <StatusMark tone="caution" icon="wrench" />
        <h3>Started</h3>
        <p><DateTime value={item.startedAt} /></p>
      </li>}
      {item.completedAt && <li>
        <StatusMark tone="good" icon="check" />
        <h3>Completed</h3>
        <p>By <UserText>{item.technicianName}</UserText>, <DateTime value={item.completedAt} /></p>
      </li>}
      {item.reviewedAt && <li>
        <StatusMark tone="good" icon="check" />
        <h3>Reviewed</h3>
        <p>By <UserText>{item.reviewedByName}</UserText>, <DateTime value={item.reviewedAt} /></p>
      </li>}
      {waiting && <li>
        <StatusMark tone="caution" icon="clock" />
        <h3>{waiting}</h3>
      </li>}
    </ol>
  </Panel>
}

function OrderDetails({ item, technician, back, updated }: { item: Order; technician: boolean; back: Back; updated: (item: Order) => void }) {
  const mounted = useMounted()
  const { start, locked, feedback } = useOrderCommands(latest => {
    updated(latest)
    // The used button is gone, so continue from the top of the updated page.
    if (mounted.current) focusHeading()
  })
  const path = 'work-orders/' + item.workOrderId
  const name = 'Work order #' + item.workOrderId
  const expected = { expectedVersion: item.version }
  const open = item.status === 'Assigned' || item.status === 'InProgress'
  const costItems: [string, ReactNode][] = item.totalCost === null ? [] : [
    ['Spare parts', <Money>{item.partsCost ?? 0}</Money>],
    ['Total maintenance cost', <Money>{item.totalCost}</Money>],
  ]

  const review = () => start({
    item, path: path + '/review', body: () => expected, saved: name + ' reviewed.',
    dialog: ({ busy, error, onCancel, onConfirm }) => <ConfirmDialog title={<>Mark work order <RecordId>{item.workOrderId}</RecordId> as reviewed?</>}
      confirm="Mark as reviewed" busy={busy} error={error} onCancel={onCancel} onConfirm={() => onConfirm({})}>
      <p>Check the maintenance details, cost and downtime first. This closes the work order and cannot be undone.</p>
    </ConfirmDialog>,
  })
  const reassign = () => start({
    item, path: path + '/reassign', saved: name + ' reassigned.',
    body: ({ technicianId, reason }) => ({ ...expected, technicianId: Number(technicianId), reason, confirmed: true }),
    dialog: props => <ReassignDialog {...props} item={item} />,
  })

  return <>
    <PageHeader back={back} title={<>Work order <RecordId>{item.workOrderId}</RecordId></>} status={<StatusBadge status={item.status} />}
      actions={technician
        ? item.status === 'Assigned' ? <Button kind="primary" icon="wrench" disabled={locked} onClick={() => start(startWork(item))}>Start work</Button>
          : item.status === 'InProgress' && <LinkButton kind="primary" icon="check" href={'#' + path + '/complete'}>Complete work</LinkButton>
        : open ? <Button icon="users" disabled={locked} onClick={reassign}>Reassign</Button>
          : item.status === 'Completed' && <Button kind="primary" icon="check" disabled={locked} onClick={review}>Mark as reviewed</Button>} />
    {feedback}
    <div className="columns">
      <div>
        <Panel title={item.source === 'Preventive' ? 'Scheduled task' : 'Problem'}>
          {item.originalTaskMissing && <p className="field-hint">{currentTask}</p>}
          <UserText block>{item.description}</UserText>
        </Panel>
        {item.completedAt && <Panel title="Completed work">
          <UserText block>{item.maintenanceDescription}</UserText>
          <Facts items={[
            ['Additional repair cost', <Money>{item.otherCost ?? 0}</Money>],
            ...costItems,
            ['Equipment downtime', downtime(item.downtimeSeconds)],
            ...item.downtimeStart ? [
              ['Shutdown start', <DateTime value={item.downtimeStart} />],
              ['Shutdown end', <DateTime value={item.downtimeEnd} />],
            ] satisfies [string, ReactNode][] : [],
          ]} />
          {item.usedParts.length > 0 && <div className="facts"><h3>Spare parts used</h3><ul>
            {item.usedParts.map(part => <li key={part.sparePartId}><UserText>{part.name}</UserText> — {part.quantity.toLocaleString('en')} used
              {part.unitPrice !== null && <> · <Money>{part.unitPrice}</Money> each</>}{part.lineCost !== null && <> · <Money>{part.lineCost}</Money></>}</li>)}
          </ul></div>}
        </Panel>}
        <Panel title="Assignment">
          <Facts items={[
            ['Equipment', <a href={'#equipment/' + item.equipmentId}><UserText>{item.equipmentName}</UserText></a>],
            ['Asset tag', <AssetTag>{item.assetTag}</AssetTag>],
            ['Location', <UserText>{item.equipmentLocation}</UserText>],
            ['Equipment status', <StatusBadge status={item.equipmentStatus} />],
            ['Technician', <UserText>{item.technicianName}</UserText>],
            ['Priority', <Priority>{item.priority}</Priority>],
            ['Type', item.source],
            // Exactly one source exists. A technician opens only requests that they submitted, and never a schedule.
            ...item.requestId ? [
              ['Maintenance request', technician ? <RecordId>{item.requestId}</RecordId>
                : <a href={'#requests/' + item.requestId}>Request <RecordId>{item.requestId}</RecordId></a>],
            ] satisfies [string, ReactNode][] : [
              ['Preventive schedule', technician ? <RecordId>{item.scheduleId!}</RecordId>
                : <a href={'#schedules/' + item.scheduleId}>Schedule <RecordId>{item.scheduleId!}</RecordId></a>],
              ['Due date', <CalendarDate value={item.scheduledDueDate} />],
            ] satisfies [string, ReactNode][],
          ]} />
        </Panel>
      </div>
      <Progress item={item} />
    </div>
  </>
}

const shutdownTime = (label: string) => (value: string, values: Record<string, string>) => {
  if (values.shutdown !== 'yes') return ''
  if (!value) return 'Enter the shutdown ' + label + '.'
  if (value < '1900') return 'Check the year.'
  if (new Date(value) > new Date()) return 'The time must not be in the future.'
  return label === 'end' && values.start && new Date(value) < new Date(values.start) ? 'The end must not be before the start.' : ''
}

interface StockPart { sparePartId: number; name: string; description: string | null; stockQuantity: number; version: number }

// An untouched quantity is 0. A cleared or unfinished one is not, so the technician must correct it.
const quantityError = (value = '0', stock: number) => !/^\d+$/.test(trimText(value)) ? 'Enter a whole number, or 0 if this part was not used.'
  : Number(trimText(value)) > stock ? 'Only ' + stock.toLocaleString('en') + ' available.' : ''

function CompletionForm({ item, back, updated }: { item: Order; back: Back; updated: (item: Order) => void }) {
  const { request } = useAuth()
  const { navigate } = useRouter()
  const toast = useToast()
  const mounted = useMounted()
  const details = 'work-orders/' + item.workOrderId
  const kept = useKeptDraft(details)
  const [available, setAvailable] = useState<StockPart[]>()
  // The last list stays on screen while a new one loads or fails. Only a current list can be used to complete the work.
  const [inventory, setInventory] = useState<{ current: boolean; error: string }>({ current: false, error: '' })
  const [inventoryLoads, setInventoryLoads] = useState(0)
  const [showQuantityErrors, setShowQuantityErrors] = useState(false)
  const [quantities, setQuantities] = useState<Record<number, string>>(() => {
    try { return kept?.parts ? JSON.parse(kept.parts) as Record<number, string> : {} }
    catch { return {} }
  })
  useEffect(() => {
    const controller = new AbortController()
    async function load() {
      const parts: StockPart[] = []
      let page = 1
      while (true) {
        const result = await request<{ items: StockPart[]; hasNext: boolean }>(
          'spare-parts?' + new URLSearchParams({ page: String(page), pageSize: '100' }), 'GET', undefined, controller.signal)
        parts.push(...result.items)
        if (!result.hasNext) break
        page++
      }
      if (controller.signal.aborted) return
      setAvailable(parts)
      setInventory({ current: true, error: '' })
    }
    load()
      .catch(error => { if (!controller.signal.aborted) setInventory({ current: false, error: errorMessage(error) }) })
    return () => controller.abort()
  }, [request, item.workOrderId, inventoryLoads])
  // Reads the stock again. The entered quantities stay as they are, even when they no longer fit.
  function reloadInventory() {
    setInventory({ current: false, error: '' })
    setInventoryLoads(value => value + 1)
  }
  const form = useForm({ details: '', cost: '', shutdown: '', start: '', end: '' }, {
    details: text('the maintenance details', 2000, { required: true, multiline: true }), cost,
    shutdown: value => value ? '' : 'Choose whether the equipment was shut down.',
    start: shutdownTime('start'), end: shutdownTime('end'),
  }, kept)
  const { values } = form
  const shut = values.shutdown === 'yes'
  const { start, locked, feedback } = useOrderCommands((latest, outcome) => {
    updated(latest)
    // A late answer must not move a technician who has left. The draft stays while the work can still be completed.
    if (!mounted.current) return
    if (latest.status === 'InProgress') {
      if (outcome !== 'conflict') return
      reloadInventory()
      showRefusal()
      return
    }
    if (outcome === 'conflict') toast('This work order was already completed. Check the saved details.', 'info')
    navigate(details, { saved: true, replace: true })
  })
  useUnsaved(form.dirty || Object.values(quantities).some(value => value !== '' && value !== '0'))
  const changedParts = Object.values(quantities).some(value => value !== '' && value !== '0')
  useKeepDraft(details, { ...values, parts: JSON.stringify(quantities) }, form.dirty || changedParts)

  const seconds = shut && values.start && values.end ? (Date.parse(values.end) - Date.parse(values.start)) / 1000 : -1

  function submit(event: FormEvent) {
    event.preventDefault()
    if (locked || !inventory.current || !form.validate()) return
    const parts = available ?? []
    // A part renamed while the pages load can be missing. Never leave out what was entered for it.
    if (Object.entries(quantities).some(([id, quantity]) => trimText(quantity) !== '0' && !parts.some(part => part.sparePartId === Number(id)))) {
      setInventory({ current: false, error: 'A part with an entered quantity is missing from this list. Nothing was sent.' })
      document.getElementById('parts-heading')?.scrollIntoView({ block: 'center' })
      return
    }
    const wrong = parts.find(part => quantityError(quantities[part.sparePartId], part.stockQuantity))
    setShowQuantityErrors(true)
    if (wrong) return document.getElementById('part-' + wrong.sparePartId)?.focus()
    const work = {
      expectedVersion: item.version, maintenanceDescription: trimText(values.details), otherCost: Number(trimText(values.cost)),
      parts: parts.map(part => ({ sparePartId: part.sparePartId, quantity: Number(trimText(quantities[part.sparePartId] ?? '0')),
        expectedVersion: part.version })).filter(part => part.quantity !== 0),
      // The fields hold local time. The server stores UTC.
      ...shut ? { downtimeStart: new Date(values.start).toISOString(), downtimeEnd: new Date(values.end).toISOString() } : {},
    }
    start({
      item, path: details + '/complete', body: () => work, saved: 'Work order #' + item.workOrderId + ' completed.',
      dialog: ({ busy, error, onCancel, onConfirm }) => <ConfirmDialog title={<>Complete work order <RecordId>{item.workOrderId}</RecordId>?</>}
        confirm="Complete work order" busy={busy} error={error} onCancel={onCancel} onConfirm={() => onConfirm({})}>
        <p>Additional repair cost: <strong><Money>{work.otherCost}</Money></strong><br />
          Equipment downtime: <strong>{downtime(shut ? seconds : 0)}</strong></p>
        <p>You cannot change these details afterwards.</p>
      </ConfirmDialog>,
    })
  }

  return <>
    <PageHeader back={back} title={<>Complete work order <RecordId>{item.workOrderId}</RecordId></>} status={<StatusBadge status={item.status} />} />
    {kept && <Notice tone="info">Your session ended before this work was saved. Your entries are back. Check them, then complete the work.</Notice>}
    {feedback}
    <form className="form panel" noValidate onSubmit={submit}>
      <div className="fields">
        <TextField {...form.field('details')} label="Maintenance details" rows={6} limit={2000} hint={<>Say what you found, what you did and what you replaced.<br />
          Record technical maintenance details only. Do not include personal or confidential information.</>} />
        <TextField {...form.field('cost')} label={'Additional repair cost (' + currency + ')'} inputMode="decimal" hint="Costs other than spare parts, such as a contractor. Enter 0 if there were none." />
        <section className="field field-wide" aria-labelledby="parts-heading">
          <h2 id="parts-heading">Spare parts used</h2>
          <p className="field-hint">Enter the quantity used for each part. Stock is deducted when you complete this work order.</p>
          {inventory.error && <p className="field-error" role="alert"><span>{inventory.error} <button type="button" className="text-button"
            onClick={reloadInventory}>Try again</button></span></p>}
          {!inventory.current && !inventory.error && <p className="field-hint">Loading the available inventory…</p>}
          {available?.length === 0 && <p className="field-hint">No spare parts are registered yet.</p>}
          {available?.map(part => {
            const id = 'part-' + part.sparePartId
            const error = showQuantityErrors ? quantityError(quantities[part.sparePartId], part.stockQuantity) : ''
            return <label className={'field' + (error ? ' field-invalid' : '')} key={part.sparePartId}>
              <span>{part.name} <span className="optional">({part.stockQuantity.toLocaleString('en')} available)</span></span>
              <input id={id} className="control" inputMode="numeric" autoComplete="off" dir="ltr"
                aria-label={'Quantity used for ' + part.name} value={quantities[part.sparePartId] ?? '0'}
                aria-invalid={!!error || undefined} aria-describedby={error ? id + '-error' : undefined}
                onChange={event => setQuantities({ ...quantities, [part.sparePartId]: event.target.value })} />
              {part.description && <span className="field-hint">{part.description}</span>}
              {error && <span className="field-error" id={id + '-error'}><Icon name="alert" size={14} />{error}</span>}
            </label>
          })}
        </section>
        <SelectField {...form.field('shutdown')} label="Was the equipment shut down?" options={[['', 'Choose an answer'], ['no', 'No'], ['yes', 'Yes']]}
          hint="Downtime counts only the time the equipment was actually stopped." />
        {shut && <>
          <TextField {...form.field('start')} label="Shutdown start" type="datetime-local" hint="Your local time." />
          <TextField {...form.field('end')} label="Shutdown end" type="datetime-local"
            hint={seconds >= 0 ? 'Equipment downtime: ' + duration(seconds).toLowerCase() + '.' : 'Your local time. It must have ended.'} />
        </>}
      </div>
      <div className="form-actions">
        <Button type="submit" kind="primary" disabled={locked || !inventory.current}>Complete work</Button>
        <Button onClick={() => navigate(back.href)}>Cancel</Button>
      </div>
    </form>
  </>
}

function OrderRecord({ id, completing, technician }: { id: string; completing: boolean; technician: boolean }) {
  const source = useRecord<Order>('work-orders', id)
  const { listHref } = useRouter()
  const list = { href: listHref('work-orders'), label: technician ? 'My work orders' : 'Work orders' }
  const back = completing ? { href: '#work-orders/' + id, label: 'Work order details' } : list
  return <RecordPage source={source} title={completing ? 'Complete work order' : 'Work order details'} name="work order" back={source.missing ? list : back}>
    {item => !completing ? <OrderDetails item={item} technician={technician} back={back} updated={source.setRecord} />
      : technician && item.status === 'InProgress' ? <CompletionForm item={item} back={back} updated={source.setRecord} /> : <>
        <PageHeader title="This work order cannot be completed now" back={back} />
        <Notice tone="info">{technician ? 'Its status is ' + statusLabel(item.status).toLowerCase() + '. Only work in progress can be completed.'
          : 'Only the assigned technician can complete a work order.'}</Notice>
      </>}
  </RecordPage>
}

export function WorkOrders() {
  const technician = useAuth().user?.role === 'Technician'
  const [, id, action] = useRouter().path
  return id ? <OrderRecord key={id} id={id} completing={action === 'complete'} technician={technician} /> : <OrderList technician={technician} />
}

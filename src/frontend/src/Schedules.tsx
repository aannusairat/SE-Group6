import { useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { useCommands, type Outcome } from './Commands'
import { Conflict, isStale, saveRecord, type Difference } from './Conflict'
import { EquipmentPicker, type EquipmentStatus } from './Equipment'
import { ListBody, ListPanel, RecordPage, useCounts, usePage, useRecord, useRowAction } from './Pages'
import { useListState, useMounted, useRouter, useUnsaved } from './router'
import { Button, IconButton, LinkButton } from './ui/Button'
import { DataTable, Facts, FilterSelect, focusHeading, Metrics, PageHeader, Pagination, Panel, SearchField, type Back } from './ui/Data'
import { ConfirmDialog } from './ui/Dialog'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { SelectField, TextField, useForm, type Option } from './ui/Form'
import { AssetTag, CalendarDate, Empty, formatNumber, RecordId, StatusBadge, statusLabel, UserText } from './ui/Format'
import { dueDate, interval, text, trimText } from './ui/validate'
import { CreateOrderDialog } from './WorkOrders'

const statuses = ['Overdue', 'Upcoming', 'Inactive'] as const

interface Row {
  scheduleId: number
  version: number
  assetTag: string
  equipmentName: string
  task: string
  intervalDays: number
  nextDueDate: string
  status: typeof statuses[number]
}

interface Schedule extends Row {
  equipmentId: number
  equipmentLocation: string | null
  equipmentStatus: EquipmentStatus
  isActive: boolean
  lastWorkOrderId: number | null
  lastDueDate: string | null
}

interface Counts { total: number; overdue: number; upcoming: number; inactive: number }

const everyDays = (days: number) => days === 1 ? 'Every day' : 'Every ' + formatNumber(days) + ' days'

// Calendar days only, so the time zone of the browser cannot move the result.
function addDays(date: string, days: number) {
  const next = new Date(date + 'T00:00:00Z')
  next.setUTCDate(next.getUTCDate() + days)
  return next.toISOString().slice(0, 10)
}

function useScheduleOrder(updated: (latest: Schedule, outcome: Outcome) => void) {
  const { start, ...commands } = useCommands<Row, Schedule>({
    record: schedule => 'schedules/' + schedule.scheduleId,
    changed: 'The schedule changed. Check its latest due date and work order.',
    unsaved: () => 'The due date is unchanged.',
    resolved: latest => 'The schedule changed. ' + (latest.lastWorkOrderId ? 'Its latest work order is #' + latest.lastWorkOrderId + '. ' : '')
      + 'Check it before continuing.',
    updated,
  })
  return {
    ...commands,
    order: (item: Row) => start({
      item, path: 'schedules/' + item.scheduleId + '/work-order', saved: 'Work order created for schedule #' + item.scheduleId + '.',
      body: ({ technicianId, priority }) => ({ expectedVersion: item.version, expectedDueDate: item.nextDueDate,
        technicianId: Number(technicianId), priority }),
      dialog: props => <CreateOrderDialog {...props} assetTag={item.assetTag} equipmentName={item.equipmentName}
        title={<>Create work order for schedule <RecordId>{item.scheduleId}</RecordId>?</>}
        note={<>This covers the work due on <strong><CalendarDate value={item.nextDueDate} /></strong>. The next due date
          becomes <strong><CalendarDate value={addDays(item.nextDueDate, item.intervalDays)} /></strong>.</>} />,
    }),
  }
}

function ScheduleList() {
  const list = useListState()
  const search = list.get('search')
  const status = statuses.find(value => value === list.get('status')) ?? ''
  const page = usePage<Row>('schedules', { page: list.page, pageSize: list.pageSize, search, status }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('schedules/summary')
  const row = useRowAction(page.reload, reload)
  const { order, locked, feedback } = useScheduleOrder((_, outcome) => row.done(outcome))
  const clear = () => list.clear('search', 'status')

  return <>
    <PageHeader title="Preventive maintenance" actions={<LinkButton kind="primary" icon="plus" href="#schedules/new">Add schedule</LinkButton>} />
    {feedback}
    <Metrics label="Schedules by status" active={status} error={error} retry={reload} onSelect={value => list.change({ status: value })} items={[
      { key: '', label: 'All schedules', value: counts?.total },
      { key: 'Overdue', label: 'Overdue', value: counts?.overdue, tone: 'danger' },
      { key: 'Upcoming', label: 'Upcoming', value: counts?.upcoming, tone: 'good' },
      { key: 'Inactive', label: 'Inactive', value: counts?.inactive, tone: 'quiet' },
    ]} />
    <ListPanel label="Schedule list" ref={row.list}>
      <div className="toolbar">
        <SearchField label="Search schedules" placeholder="Equipment or task" value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Status" value={status} options={[['', 'All statuses'], ...statuses.map(value => [value, statusLabel(value)] as const)]}
          onChange={value => list.change({ status: value })} />
        {(search || status) && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      <ListBody label="schedules" page={page} empty={search || status
        ? <EmptyState title="No schedules match" action={<Button onClick={clear}>Clear filters</Button>}>
          {search ? 'Try another equipment name, tag or task.' : 'No schedule has this status right now.'}
        </EmptyState>
        : <EmptyState title="No preventive schedules yet" action={<LinkButton kind="primary" icon="plus" href="#schedules/new">Add schedule</LinkButton>}>
          Plan regular work for a machine. MMS shows when it is due.
        </EmptyState>}>
        <DataTable caption="Preventive schedules" rows={page.items ?? []} busy={page.busy} rowKey={item => item.scheduleId} columns={[
          { header: 'Schedule', kind: 'title', width: '32%', cell: item => <>
            <a className="row-title" href={'#schedules/' + item.scheduleId} aria-label={'Schedule ' + item.scheduleId}><RecordId>{item.scheduleId}</RecordId></a>
            <span className="row-note clamp" dir="auto">{item.task}</span>
          </> },
          { header: 'Equipment', cell: item => <span><AssetTag>{item.assetTag}</AssetTag><span className="row-note"><UserText>{item.equipmentName}</UserText></span></span> },
          { header: 'Next due', width: '10rem', cell: item => <span><CalendarDate value={item.nextDueDate} />
            <span className="row-note">{everyDays(item.intervalDays)}</span></span> },
          { header: 'Status', width: '8.5rem', cell: item => <StatusBadge status={item.status} /> },
          { header: 'Actions', kind: 'actions', width: '9.5rem', cell: item => <span className="row-actions">
            {item.status !== 'Inactive' && <IconButton icon="wrench" label={'Create work order for schedule ' + item.scheduleId}
              disabled={locked} onClick={() => order(item)} />}
            <LinkButton small kind="quiet" icon="eye" href={'#schedules/' + item.scheduleId} label={'Details for schedule ' + item.scheduleId}>Details</LinkButton>
          </span> },
        ]} />
        <Pagination label="Schedule" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
  </>
}

function ScheduleDetails({ item, back, updated }: { item: Schedule; back: Back; updated: (item: Schedule) => void }) {
  const mounted = useMounted()
  const { order, locked, feedback } = useScheduleOrder(latest => {
    updated(latest)
    if (mounted.current) focusHeading()
  })

  return <>
    <PageHeader back={back} title={<>Schedule <RecordId>{item.scheduleId}</RecordId></>} status={<StatusBadge status={item.status} />}
      actions={<>
        <LinkButton icon="edit" href={'#schedules/' + item.scheduleId + '/edit'}>Edit schedule</LinkButton>
        {item.isActive && <Button kind="primary" icon="wrench" disabled={locked} onClick={() => order(item)}>Create work order</Button>}
      </>} />
    {feedback}
    <div className="columns">
      <div>
        <Panel title="Task"><UserText block>{item.task}</UserText></Panel>
        <Panel title="Equipment">
          <Facts items={[
            ['Equipment', <a href={'#equipment/' + item.equipmentId}><UserText>{item.equipmentName}</UserText></a>],
            ['Asset tag', <AssetTag>{item.assetTag}</AssetTag>],
            ['Location', <UserText>{item.equipmentLocation}</UserText>],
            ['Equipment status', <StatusBadge status={item.equipmentStatus} />],
          ]} />
        </Panel>
      </div>
      <Panel title="Plan">
        <Facts items={[
          ['Next due date', <CalendarDate value={item.nextDueDate} />, 'wide'],
          ['Frequency', everyDays(item.intervalDays), 'wide'],
          ['Latest work order', item.lastWorkOrderId ? <>
            <a href={'#work-orders/' + item.lastWorkOrderId}>Work order <RecordId>{item.lastWorkOrderId}</RecordId></a>
            <p className="field-hint">For the work due on <CalendarDate value={item.lastDueDate} />.</p>
          </> : <Empty>None yet</Empty>, 'wide'],
        ]} />
      </Panel>
    </div>
  </>
}

const draftOf = (item?: Schedule) => ({
  equipment: item?.equipmentName ?? '', task: item?.task ?? '', intervalDays: item ? String(item.intervalDays) : '',
  nextDueDate: item?.nextDueDate ?? '', state: item && !item.isActive ? 'Inactive' : 'Active',
})

function ScheduleForm({ item, back }: { item?: Schedule; back: Back }) {
  const { request } = useAuth()
  const { navigate } = useRouter()
  const mounted = useMounted()
  const toast = useToast()
  const [saved, setSaved] = useState(item)
  const [picked, setPicked] = useState<Option>()
  const [stale, setStale] = useState(false)
  const [deactivating, setDeactivating] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const form = useForm(draftOf(item), {
    equipment: () => item || picked ? '' : 'Choose equipment from the list.',
    task: text('the maintenance task', 2000, { required: true, multiline: true }), intervalDays: interval,
    // An order can move the saved date past the limit. It may stay.
    nextDueDate: (value, values) => value === saved?.nextDueDate ? '' : dueDate(value, values),
  })
  useUnsaved(form.dirty)

  async function save() {
    const { state, ...values } = form.values
    const plan = { task: trimText(values.task), intervalDays: Number(trimText(values.intervalDays)), nextDueDate: values.nextDueDate }
    setDeactivating(false)
    setBusy(true)
    try {
      if (saved) {
        const path = 'schedules/' + saved.scheduleId
        const { unchanged } = await saveRecord<Schedule>(request, path, saved.version, { ...plan, isActive: state === 'Active' })
        toast(unchanged ? 'No changes to save. The schedule is unchanged.' : 'Schedule #' + saved.scheduleId + ' updated.', unchanged ? 'info' : 'success')
        if (mounted.current) navigate(path, { saved: true })
      } else {
        const { scheduleId } = await request<{ scheduleId: number }>('schedules', 'POST', { ...plan, equipmentId: Number(picked!.key) })
        toast('Schedule #' + scheduleId + ' added.')
        if (mounted.current) navigate('schedules/' + scheduleId, { saved: true, replace: true })
      }
    } catch (error) {
      const uncertain = !saved && (!(error instanceof ApiError) || error.status >= 500)
      if (isStale(error)) setStale(true)
      else if (error instanceof ApiError && error.type === 'urn:mms:occurrence-exists') form.fail('nextDueDate', error.message)
      else setError(uncertain ? 'The schedule may have been saved. Check the schedule list before trying again.' : errorMessage(error))
      setBusy(false)
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (stale || !form.validate()) return
    if (saved?.isActive && form.values.state === 'Inactive') setDeactivating(true)
    else void save()
  }

  const compare = (latest: Schedule): Difference[] => ([
    ['Maintenance task', 'task'], ['Days between maintenance', 'intervalDays'], ['Next due date', 'nextDueDate'], ['Schedule status', 'state'],
  ] as const).map(([label, name]) => [label, draftOf(latest)[name], trimText(form.values[name])])

  return <>
    <PageHeader back={back} title={saved ? 'Edit schedule' : 'Add schedule'} status={saved && <RecordId>{saved.scheduleId}</RecordId>} />
    <Notice>{error}</Notice>
    {stale && saved && <Conflict<Schedule> path={'schedules/' + saved.scheduleId} compare={compare}
      keepDraft={latest => { setSaved(latest); form.rebase(draftOf(latest)); setStale(false) }}
      useSaved={latest => { setSaved(latest); form.reset(draftOf(latest)); setStale(false) }} />}
    <form className="form panel" noValidate onSubmit={submit}>
      <fieldset disabled={busy}>
        {saved ? <Notice tone="info">
          <AssetTag>{saved.assetTag}</AssetTag> <UserText>{saved.equipmentName}</UserText>. The equipment cannot change. For another machine,
          make this schedule inactive and add a new one.
        </Notice> : null}
        <div className="fields">
          {!saved && <EquipmentPicker field={form.field('equipment')} picked={picked} setPicked={setPicked}
            accept={text => form.accept('equipment', text)} hint="Choose the machine that needs regular maintenance." />}
          <TextField {...form.field('task')} label="Maintenance task" rows={4} limit={2000}
            hint={saved?.lastWorkOrderId ? 'Work orders already created from this schedule keep their saved task.' : 'Say what the technician must do each time.'} />
          <TextField {...form.field('intervalDays')} label="Days between maintenance" inputMode="numeric" hint="For example 7 for weekly or 30 for monthly." />
          <TextField {...form.field('nextDueDate')} label="Next due date" type="date" hint="A past date shows the schedule as overdue." />
          {saved && <SelectField {...form.field('state')} label="Schedule status" options={[['Active', 'Active'], ['Inactive', 'Inactive']]}
            hint="Only an active schedule can create work orders." />}
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={stale}>{saved ? 'Save changes' : 'Add schedule'}</Button>
          <Button onClick={() => navigate(back.href)}>Cancel</Button>
        </div>
      </fieldset>
    </form>
    {deactivating && saved && <ConfirmDialog title={<>Deactivate schedule <RecordId>{saved.scheduleId}</RecordId>?</>} confirm="Deactivate schedule" danger
      onCancel={() => setDeactivating(false)} onConfirm={() => void save()}>
      <p>It leaves the upcoming and overdue lists. Work orders that already exist stay open. You can activate it again later.</p>
    </ConfirmDialog>}
  </>
}

function ScheduleRecord({ id, editing }: { id: string; editing: boolean }) {
  const source = useRecord<Schedule>('schedules', id)
  const { listHref } = useRouter()
  const list = { href: listHref('schedules'), label: 'Preventive maintenance' }
  const back = editing ? { href: '#schedules/' + id, label: 'Schedule details' } : list
  return <RecordPage source={source} title={editing ? 'Edit schedule' : 'Schedule details'} name="schedule" back={source.missing ? list : back}>
    {item => editing ? <ScheduleForm item={item} back={back} /> : <ScheduleDetails item={item} back={back} updated={source.setRecord} />}
  </RecordPage>
}

export function Schedules() {
  const { path, listHref } = useRouter()
  const [, id, action] = path
  if (!id) return <ScheduleList />
  if (id === 'new') return <ScheduleForm back={{ href: listHref('schedules'), label: 'Preventive maintenance' }} />
  return <ScheduleRecord key={id + '/' + action} id={id} editing={action === 'edit'} />
}

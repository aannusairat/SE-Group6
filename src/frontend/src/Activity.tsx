import { useState, type ReactNode } from 'react'
import { ListBody, ListPanel, usePage } from './Pages'
import { useListState } from './router'
import { Button } from './ui/Button'
import { DataTable, Facts, FilterSelect, PageHeader, Pagination, SearchField } from './ui/Data'
import { Dialog } from './ui/Dialog'
import { EmptyState } from './ui/Feedback'
import { AssetTag, DateTime, RecordId, UserText } from './ui/Format'
import { Icon, type IconName } from './ui/Icon'

const events = {
  UserCreated: ['User created', 'user', 'User'],
  UserUpdated: ['User details updated', 'user', 'User'],
  RoleChanged: ['User role changed', 'users', 'User'],
  UserDeactivated: ['User deactivated', 'power', 'User'],
  UserReactivated: ['User reactivated', 'power', 'User'],
  PasswordReset: ['Password reset by an administrator', 'lock', 'User'],
  PasswordChanged: ['Own password changed', 'lock', 'User'],
  FacilityUpdated: ['Facility updated', 'facility', 'Facility'],
  EquipmentRegistered: ['Equipment registered', 'plus', 'Equipment'],
  EquipmentUpdated: ['Equipment updated', 'equipment', 'Equipment'],
  WorkOrderReassigned: ['Work order reassigned', 'wrench', 'Work order'],
} as const satisfies Record<string, readonly [string, IconName, string]>

interface Entry {
  activityId: number
  eventType: keyof typeof events
  occurredAt: string
  actorId: number
  actorName: string
  targetId: number
  targetName: string
  assetTag: string | null
  reason: string | null
  previousAssigneeName: string | null
  newAssigneeName: string | null
}

const filters = ['eventType', 'actor', 'search', 'from', 'to']
const validDate = (value: string) => /^[2-9]\d{3}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(Date.parse(value)) && value <= '9998-12-31'

// The dates are local days, so the exclusive end is the start of the next local day.
function startOfDay(date: string, offset = 0) {
  const day = new Date(date + 'T00:00')
  day.setDate(day.getDate() + offset)
  return day.toISOString()
}

function DateFilter({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  const [text, setText] = useState(value)
  const [shown, setShown] = useState(value)
  if (shown !== value) {
    setShown(value)
    setText(value)
  }
  return <label className="filter filter-date">
    <span className="filter-label">{label}</span>
    <input className="control" type="date" min="2000-01-01" max="9998-12-31" value={text} onChange={event => {
      const next = event.target.value
      setText(next)
      // A partly typed year is not a filter yet.
      if (!next || validDate(next)) onChange(next)
    }} />
  </label>
}

function Target({ entry }: { entry: Entry }) {
  return <span className="target">
    {entry.assetTag && <AssetTag>{entry.assetTag}</AssetTag>}
    <UserText>{entry.targetName}</UserText>
    {(!entry.assetTag || entry.eventType === 'WorkOrderReassigned') && <RecordId>{entry.targetId}</RecordId>}
  </span>
}

function EntryDetails({ entry, close }: { entry: Entry; close: () => void }) {
  const [label, , kind] = events[entry.eventType]
  const order = entry.eventType === 'WorkOrderReassigned'
  return <Dialog title={label} kind="sheet" onClose={close}>
    <div className="dialog-body">
      <Facts items={[
        [order ? 'Equipment' : 'Target', <UserText>{entry.targetName}</UserText>, 'wide'],
        ['Target type', kind],
        entry.assetTag && !order ? ['Asset tag', <AssetTag>{entry.assetTag}</AssetTag>] : [kind + ' ID', <RecordId>{entry.targetId}</RecordId>],
        ...order ? [
          ['Previous technician', <UserText>{entry.previousAssigneeName}</UserText>],
          ['New technician', <UserText>{entry.newAssigneeName}</UserText>],
          ['Reason', <UserText block>{entry.reason}</UserText>, 'wide'],
        ] satisfies [string, ReactNode, 'wide'?][] : [],
        ['Performed by', <UserText>{entry.actorName}</UserText>],
        ['Performed by user ID', <RecordId>{entry.actorId}</RecordId>],
        ['Date', <DateTime value={entry.occurredAt} />, 'wide'],
        ['Exact time (UTC)', <span className="figures">{new Date(entry.occurredAt).toISOString().replace('T', ' ').slice(0, 19)}</span>, 'wide'],
        ['Activity ID', <RecordId>{entry.activityId}</RecordId>, 'wide'],
      ]} />
      <p className="field-hint">Activity records are permanent. They never contain passwords{order ? '' : ' or changed values'}.</p>
    </div>
  </Dialog>
}

export function Activity() {
  const list = useListState()
  const [open, setOpen] = useState<Entry>()
  const eventType = list.get('eventType') in events ? list.get('eventType') : ''
  const [actor, search] = [list.get('actor'), list.get('search')]
  const [from, to] = ['from', 'to'].map(name => validDate(list.get(name)) ? list.get(name) : '')
  const reversed = !!from && !!to && from > to
  const page = usePage<Entry>('activity', {
    page: list.page, pageSize: list.pageSize, eventType, actor, search,
    // A reversed range is not sent. The message below explains it.
    from: from && !reversed ? startOfDay(from) : '', before: to && !reversed ? startOfDay(to, 1) : '',
  }, list.setPage)
  const filtered = !!(eventType || actor || search || from || to)
  const clear = () => list.clear(...filters)

  return <>
    <PageHeader title="Activity log" />
    <ListPanel label="Activity list">
      <div className="toolbar">
        <SearchField label="Search target" placeholder="User, facility or equipment" value={search} onSearch={value => list.change({ search: value })} />
        <SearchField label="Performed by" value={actor} onSearch={value => list.change({ actor: value })} />
        <FilterSelect label="Activity" value={eventType} onChange={value => list.change({ eventType: value })}
          options={[['', 'All activity'], ...Object.entries(events).map(([type, [label]]) => [type, label] as const)]} />
        <DateFilter label="From" value={from} onChange={value => list.change({ from: value })} />
        <DateFilter label="To" value={to} onChange={value => list.change({ to: value })} />
        {filtered && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      {reversed && <p className="field-error toolbar-error" role="alert"><Icon name="alert" size={14} />The start date must not be after the end date. The dates are ignored until you correct them.</p>}
      <ListBody label="activity" page={page} empty={filtered
        ? <EmptyState title="No activity matches" action={<Button onClick={clear}>Clear filters</Button>}>
          Try another name, a wider date range or another activity.
        </EmptyState>
        : <EmptyState title="No activity recorded yet">Account, facility and equipment changes and work order handoffs appear here.</EmptyState>}>
        <DataTable caption="Activity log" rows={page.items ?? []} busy={page.busy} rowKey={entry => entry.activityId} columns={[
          { header: 'Activity', kind: 'title', width: '30%', cell: entry => {
            const [label, icon] = events[entry.eventType]
            return <button type="button" className="row-button activity-button" aria-haspopup="dialog" onClick={() => setOpen(entry)}>
              <Icon name={icon} size={16} /><span>{label}</span><span className="visually-hidden">, open full details</span>
            </button>
          } },
          { header: 'Target', cell: entry => <Target entry={entry} /> },
          { header: 'Performed by', width: '20%', cell: entry => <UserText>{entry.actorName}</UserText> },
          { header: 'Date', width: '11.5rem', cell: entry => <DateTime value={entry.occurredAt} /> },
        ]} />
        <Pagination label="Activity" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
    {open && <EntryDetails entry={open} close={() => setOpen(undefined)} />}
  </>
}

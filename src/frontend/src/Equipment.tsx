import { useCallback, useState, type FormEvent, type ReactNode } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { Conflict, isStale, saveRecord, type Difference } from './Conflict'
import { EquipmentSensors } from './Monitoring'
import { ListBody, ListPanel, RecordPage, useCounts, usePage, useRecord } from './Pages'
import { useListState, useMounted, useRouter, useUnsaved } from './router'
import { Button, LinkButton } from './ui/Button'
import { DataTable, Facts, FilterSelect, Metrics, PageHeader, Pagination, Panel, SearchField, type Column } from './ui/Data'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { Combobox, SelectField, TextField, useForm, type Option } from './ui/Form'
import { AssetTag, CalendarDate, DateTime, Downtime, Money, StatusBadge, statusLabel, UserText } from './ui/Format'
import { text, trimText } from './ui/validate'

export type EquipmentStatus = 'Operational' | 'UnderMaintenance' | 'OutOfService'

interface Item {
  version: number
  equipmentId: number
  name: string
  assetTag: string
  description: string | null
  category: string | null
  manufacturer: string | null
  model: string | null
  serialNumber: string | null
  installationDate: string | null
  location: string | null
  registeredAt: string | null
  status: EquipmentStatus
}

// Chooses one registered machine. Typed text alone is not a choice.
export function EquipmentPicker({ field, picked, setPicked, accept, hint }: {
  field: ReturnType<ReturnType<typeof useForm>['field']>
  picked?: Option
  setPicked: (option?: Option) => void
  accept: (text: string) => void
  hint: ReactNode
}) {
  const { request } = useAuth()
  const load = useCallback(async (search: string, signal: AbortSignal) => {
    const page = await request<{ items: Pick<Item, 'equipmentId' | 'assetTag' | 'name'>[]; totalCount: number }>(
      'equipment/options?' + new URLSearchParams({ search, pageSize: '20' }), 'GET', undefined, signal)
    return { total: page.totalCount, options: page.items.map(item => ({ key: String(item.equipmentId), text: item.name,
      detail: <span><AssetTag>{item.assetTag}</AssetTag></span> })) }
  }, [request])
  return <Combobox {...field} wide label="Equipment" load={load} placeholder="Search by name or asset tag"
    hint={picked ? <>Selected: {picked.detail}</> : hint}
    onChange={value => { setPicked(undefined); field.onChange(value) }}
    onPick={option => { setPicked(option); accept(option.text) }}
    onBlur={undefined} />
}

type Row = Pick<Item, 'equipmentId' | 'name' | 'assetTag' | 'status' | 'version' | 'location'>
interface Counts { total: number; operational: number; underMaintenance: number; outOfService: number }

const statuses: EquipmentStatus[] = ['Operational', 'UnderMaintenance', 'OutOfService']
const statusOptions = statuses.map(status => [status, statusLabel(status)] as const)

function EquipmentList() {
  const admin = useAuth().user?.role === 'Administrator'
  const list = useListState()
  const search = list.get('search')
  const status = statuses.find(value => value === list.get('status')) ?? ''
  const page = usePage<Row>('equipment', { page: list.page, pageSize: list.pageSize, search, status }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('equipment/summary')

  return <>
    <PageHeader title="Equipment" actions={admin && <LinkButton kind="primary" icon="plus" href="#equipment/new">Register equipment</LinkButton>} />
    <Metrics label="Equipment by status" active={status} error={error} retry={reload} onSelect={value => list.change({ status: value })} items={[
      { key: '', label: 'All equipment', value: counts?.total },
      { key: 'Operational', label: 'Operational', value: counts?.operational, tone: 'good' },
      { key: 'UnderMaintenance', label: 'Under maintenance', value: counts?.underMaintenance, tone: 'caution' },
      { key: 'OutOfService', label: 'Out of service', value: counts?.outOfService, tone: 'danger' },
    ]} />
    <ListPanel label="Equipment list">
      <div className="toolbar">
        <SearchField label="Search equipment" placeholder="Search by name or asset tag" value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Status" value={status} options={[['', 'All statuses'], ...statusOptions]} onChange={value => list.change({ status: value })} />
        {(search || status) && <Button kind="quiet" icon="close" onClick={() => list.clear('search', 'status')}>Clear filters</Button>}
      </div>
      <ListBody label="equipment" page={page} empty={search || status
        ? <EmptyState title="No equipment matches" action={<Button onClick={() => list.clear('search', 'status')}>Clear filters</Button>}>
          {search ? 'Try another name or asset tag.' : 'No equipment has this status.'}
        </EmptyState>
        : <EmptyState title="No equipment registered yet" action={admin && <LinkButton kind="primary" icon="plus" href="#equipment/new">Register equipment</LinkButton>}>
          {admin ? 'Register the first machine. MMS assigns its asset tag.' : 'An administrator registers equipment.'}
        </EmptyState>}>
        <DataTable caption="Equipment" rows={page.items ?? []} busy={page.busy} rowKey={row => row.equipmentId} columns={[
          { header: 'Asset tag', width: '10rem', cell: row => <AssetTag>{row.assetTag}</AssetTag> },
          { header: 'Name', kind: 'title', cell: row => <a className="row-title" href={'#equipment/' + row.equipmentId}><UserText>{row.name}</UserText></a> },
          { header: 'Location', cell: row => <UserText>{row.location}</UserText> },
          { header: 'Status', width: '11.5rem', cell: row => <StatusBadge status={row.status} /> },
          { header: 'Actions', kind: 'actions', width: admin ? '11.5rem' : '7rem', cell: row => <span className="row-actions">
            {admin && <LinkButton small kind="quiet" icon="edit" href={'#equipment/' + row.equipmentId + '/edit'} label={'Edit ' + row.assetTag}>Edit</LinkButton>}
            <LinkButton small kind="quiet" icon="eye" href={'#equipment/' + row.equipmentId} label={'Details for ' + row.assetTag}>Details</LinkButton>
          </span> },
        ]} />
        <Pagination label="Equipment" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
  </>
}

// The last three values are empty for technicians, who read summaries only (BR-12).
interface CompletedWork {
  source: string
  completedAt: string
  maintenanceDescription: string
  downtimeSeconds: number
  workOrderId: number | null
  technicianName: string | null
  totalCost: number | null
}

function MaintenanceHistory({ equipmentId }: { equipmentId: number }) {
  const role = useAuth().user?.role
  const [number, setNumber] = useState(1)
  const page = usePage<CompletedWork>('equipment/' + equipmentId + '/history', { page: number, pageSize: 10 }, setNumber)
  // Technicians receive no work order number, so the place in the list identifies a row.
  const rows = (page.items ?? []).map((item, index) => ({ ...item, key: page.first + index }))
  const detailed: Column<CompletedWork>[] = role === 'Technician' ? [] : [
    { header: 'Technician', cell: row => <UserText>{row.technicianName}</UserText> },
    { header: 'Total cost', width: '9rem', cell: row => <Money>{row.totalCost ?? 0}</Money> },
  ]
  return <ListPanel label="Maintenance history">
    <header className="list-head"><h2>Maintenance history</h2></header>
    <ListBody label="maintenance history" page={page} empty={<EmptyState title="No completed maintenance yet">
      Completed work orders for this equipment appear here.
    </EmptyState>}>
      <DataTable caption="Maintenance history" rows={rows} busy={page.busy} rowKey={row => row.key} columns={[
        { header: 'Completed', width: '11rem', cell: row => <DateTime value={row.completedAt} /> },
        { header: 'Work done', kind: 'title', cell: row => role === 'Supervisor' && row.workOrderId
          ? <a className="row-title" href={'#work-orders/' + row.workOrderId}><UserText>{row.maintenanceDescription}</UserText></a>
          : <UserText>{row.maintenanceDescription}</UserText> },
        { header: 'Type', width: '7.5rem', cell: row => row.source },
        { header: 'Downtime', width: '8.5rem', cell: row => <Downtime seconds={row.downtimeSeconds} /> },
        ...detailed,
      ]} />
      <Pagination label="Maintenance history" page={number} pageSize={10} total={page.total} disabled={page.busy} onPage={setNumber} />
    </ListBody>
  </ListPanel>
}

function EquipmentDetails({ item, back }: { item: Item; back: { href: string; label: string } }) {
  const role = useAuth().user?.role
  const admin = role === 'Administrator'
  return <>
    <PageHeader back={back} title={<UserText>{item.name}</UserText>}
      status={<><AssetTag>{item.assetTag}</AssetTag><StatusBadge status={item.status} /></>}
      actions={admin && <LinkButton kind="primary" icon="edit" href={'#equipment/' + item.equipmentId + '/edit'}>Edit equipment</LinkButton>} />
    <div className="columns">
      <div>
        <Panel title="Identification">
          <Facts items={[
            ['Category', <UserText>{item.category}</UserText>],
            ['Location', <UserText>{item.location}</UserText>],
            ['Manufacturer', <UserText>{item.manufacturer}</UserText>],
            ['Model', <UserText>{item.model}</UserText>],
            ['Serial number', <UserText>{item.serialNumber}</UserText>],
          ]} />
        </Panel>
        <Panel title="Description"><UserText block>{item.description}</UserText></Panel>
        {role !== 'Technician' && <EquipmentSensors key={item.equipmentId} equipmentId={item.equipmentId} assetTag={item.assetTag} />}
      </div>
      <Panel title="Record">
        <Facts items={[
          ['Asset tag', <><AssetTag>{item.assetTag}</AssetTag><p className="field-hint">Assigned by MMS. It never changes.</p></>, 'wide'],
          ['Installation date', <CalendarDate value={item.installationDate} />, 'wide'],
          ['Registered', <DateTime value={item.registeredAt} />, 'wide'],
        ]} />
      </Panel>
    </div>
    <MaintenanceHistory equipmentId={item.equipmentId} />
  </>
}

const draftOf = (item?: Item) => ({
  name: item?.name ?? '', status: item?.status ?? 'Operational', category: item?.category ?? '', location: item?.location ?? '',
  manufacturer: item?.manufacturer ?? '', model: item?.model ?? '', serialNumber: item?.serialNumber ?? '',
  installationDate: item?.installationDate ?? '', description: item?.description ?? '',
})

const labels: [keyof ReturnType<typeof draftOf>, string][] = [
  ['name', 'Equipment name'], ['status', 'Status'], ['category', 'Category'], ['location', 'Location'], ['manufacturer', 'Manufacturer'],
  ['model', 'Model'], ['serialNumber', 'Serial number'], ['installationDate', 'Installation date'], ['description', 'Description'],
]

function EquipmentForm({ item, back }: { item?: Item; back: { href: string; label: string } }) {
  const { request } = useAuth()
  const { navigate } = useRouter()
  const mounted = useMounted()
  const toast = useToast()
  const [version, setVersion] = useState(item?.version ?? 0)
  const [stale, setStale] = useState(false)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  // Records from before v0.4.0 may have no category or location. Do not force a guess.
  const categoryRequired = !item || !!item.category
  const locationRequired = !item || !!item.location
  const form = useForm(draftOf(item), {
    name: text('the equipment name', 150, { required: true }),
    category: text('the category', 100, { required: categoryRequired }), location: text('the location', 200, { required: locationRequired }),
    manufacturer: text('the manufacturer', 100), model: text('the model', 100), serialNumber: text('the serial number', 100),
    description: text('the description', 2000, { multiline: true }),
  })
  useUnsaved(form.dirty)

  const suggest = (field: string) => async (search: string, signal: AbortSignal) => {
    const values = await request<string[]>('equipment/suggestions?' + new URLSearchParams({ field, search }), 'GET', undefined, signal)
    return { options: values.map(value => ({ key: value, text: value })) }
  }

  async function save(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (stale || !form.validate()) return
    const values = Object.fromEntries(Object.entries(form.values).map(([name, value]) => [name, trimText(value) || null]))
    setBusy(true)
    try {
      if (item) {
        const path = 'equipment/' + item.equipmentId
        const { unchanged } = await saveRecord<Item>(request, path, version, values)
        toast(unchanged ? 'No changes to save. ' + item.assetTag + ' is unchanged.' : item.assetTag + ' updated.', unchanged ? 'info' : 'success')
        if (mounted.current) navigate(path, { saved: true })
      } else {
        const saved = await request<Item>('equipment', 'POST', values)
        toast('Equipment registered with asset tag ' + saved.assetTag + '.')
        if (mounted.current) navigate('equipment/' + saved.equipmentId, { saved: true, replace: true })
      }
    } catch (error) {
      const uncertain = !item && (!(error instanceof ApiError) || error.status >= 500)
      if (isStale(error)) setStale(true)
      else setError(uncertain ? 'The registration may have completed. Check the equipment list before trying again.' : errorMessage(error))
      setBusy(false)
    }
  }

  const compare = (latest: Item): Difference[] => labels.map(([name, label]) => {
    const show = (value: string) => name === 'status' ? statusLabel(value as EquipmentStatus) : trimText(value)
    return [label, show(draftOf(latest)[name]), show(form.values[name])]
  })

  return <>
    <PageHeader back={back} title={item ? 'Edit equipment' : 'Register equipment'} status={item && <AssetTag>{item.assetTag}</AssetTag>} />
    <Notice>{error}</Notice>
    {stale && item && <Conflict<Item> path={'equipment/' + item.equipmentId} compare={compare}
      keepDraft={latest => { setVersion(latest.version); form.rebase(draftOf(latest)); setStale(false) }}
      useSaved={latest => { setVersion(latest.version); form.reset(draftOf(latest)); setStale(false) }} />}
    <form className="form panel" noValidate onSubmit={save}>
      <fieldset disabled={busy}>
        <div className="fields">
          <TextField {...form.field('name')} label="Equipment name"
            hint={item ? 'The asset tag and registration time are set by MMS and cannot change.' : 'MMS assigns the asset tag when you register.'} />
          <SelectField {...form.field('status')} label="Status" options={statusOptions} />
          <Combobox {...form.field('category')} label="Category" optional={!categoryRequired} allowCustom load={suggest('category')}
            hint="Choose a saved category or type a new one." />
          <Combobox {...form.field('location')} label="Location" optional={!locationRequired} allowCustom load={suggest('location')}
            hint="Choose a saved location or type a new one." />
          <TextField {...form.field('manufacturer')} label="Manufacturer" optional />
          <TextField {...form.field('model')} label="Model" optional />
          <TextField {...form.field('serialNumber')} label="Serial number" optional />
          <TextField {...form.field('installationDate')} label="Installation date" type="date" optional />
          <TextField {...form.field('description')} label="Description" rows={4} limit={2000} optional />
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={stale}>{item ? 'Save changes' : 'Register equipment'}</Button>
          <Button onClick={() => navigate(back.href)}>Cancel</Button>
        </div>
      </fieldset>
    </form>
  </>
}

function EquipmentRecord({ id, editing }: { id: string; editing: boolean }) {
  const source = useRecord<Item>('equipment', id)
  const { listHref } = useRouter()
  const back = editing ? { href: '#equipment/' + id, label: 'Equipment details' } : { href: listHref('equipment'), label: 'Equipment' }
  return <RecordPage source={source} title={editing ? 'Edit equipment' : 'Equipment details'} name="equipment record" back={back}>
    {item => editing ? <EquipmentForm item={item} back={back} /> : <EquipmentDetails item={item} back={back} />}
  </RecordPage>
}

export function Equipment() {
  const { user } = useAuth()
  const { path, listHref } = useRouter()
  const admin = user?.role === 'Administrator'
  const [, id, action] = path
  if (!id) return <EquipmentList />
  if ((id === 'new' || action === 'edit') && !admin) return <>
    <PageHeader title="No access to this page" back={{ href: listHref('equipment'), label: 'Equipment' }} />
    <Notice>Only administrators can register or edit equipment.</Notice>
  </>
  if (id === 'new') return <EquipmentForm back={{ href: listHref('equipment'), label: 'Equipment' }} />
  return <EquipmentRecord id={id} editing={action === 'edit'} />
}

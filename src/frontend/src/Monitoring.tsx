import { useEffect, useState, type ReactNode } from 'react'
import { ListBody, ListPanel, useCounts, usePage, useRecord } from './Pages'
import { useListState } from './router'
import { Button } from './ui/Button'
import { Meter } from './ui/Charts'
import { DataTable, Facts, FilterSelect, Metrics, PageHeader, Pagination, Panel, SearchField } from './ui/Data'
import { Dialog } from './ui/Dialog'
import { EmptyState, LoadError, Skeleton } from './ui/Feedback'
import { AssetTag, DateTime, Empty, formatNumber, formatTime, RecordId, StatusBadge, statusLabel, UserText } from './ui/Format'

const statuses = ['Exceeded', 'WithinThreshold'] as const

interface Reading {
  readingId: number
  equipmentId: number
  assetTag: string
  equipmentName: string
  sensorType: string
  unit: string
  thresholdValue: number
  value: number
  recordedAt: string
  alert: { alertId: number; message: string; generatedAt: string } | null
}

interface Counts { total: number; exceeded: number; withinThreshold: number }

interface Sensor {
  sensorId: number
  sensorType: string
  unit: string
  thresholdValue: number
  isActive: boolean
  latestValue: number | null
  latestRecordedAt: string | null
  latestExceeded: boolean | null
}

function Measure({ value, unit }: { value: number; unit: string }) {
  return <span className="figures">{formatNumber(value)}{'\u00a0'}<bdi>{unit}</bdi></span>
}

// The limit line stands at four fifths of the scale, so an exceeded threshold stays visible.
const limit = .8

function ThresholdMeter({ value, threshold, exceeded }: { value: number; threshold: number; exceeded: boolean }) {
  return <Meter share={value / threshold * limit} limit={limit} tone={exceeded ? 'danger' : 'good'} />
}

const statusOf = (exceeded: boolean) => exceeded ? 'Exceeded' : 'WithinThreshold'

function ReadingDetails({ reading, close }: { reading: Reading; close: () => void }) {
  const { alert } = reading
  return <Dialog title={alert ? 'Sensor alert' : 'Sensor reading'} kind="sheet" onClose={close}>
    <div className="dialog-body">
      <Facts items={[
        ...alert ? [['Alert', <UserText block>{alert.message}</UserText>, 'wide'] as [string, ReactNode, 'wide']] : [],
        ['Equipment', <a href={'#equipment/' + reading.equipmentId}><UserText>{reading.equipmentName}</UserText></a>, 'wide'],
        ['Asset tag', <AssetTag>{reading.assetTag}</AssetTag>],
        ['Sensor', <UserText>{reading.sensorType}</UserText>],
        ['Reading', <Measure value={reading.value} unit={reading.unit} />],
        ['Threshold', <Measure value={reading.thresholdValue} unit={reading.unit} />],
        ['Recorded', <DateTime value={reading.recordedAt} />],
        ...alert ? [['Alert created', <DateTime value={alert.generatedAt} />] as [string, ReactNode]] : [],
        ['Reading ID', <RecordId>{reading.readingId}</RecordId>],
        ...alert ? [['Alert ID', <RecordId>{alert.alertId}</RecordId>] as [string, ReactNode]] : [],
      ]} />
      <p className="field-hint">MMS simulates these values. An alert does not create a maintenance request.</p>
    </div>
  </Dialog>
}

// The time of the last successful load. A failed load clears its data, and so the time.
function useLoadedAt(data: unknown) {
  const [time, setTime] = useState(0)
  useEffect(() => setTime(data ? Date.now() : 0), [data])
  return time
}

export function Monitoring() {
  const list = useListState()
  const [open, setOpen] = useState<Reading>()
  const search = list.get('search')
  const status = statuses.find(value => value === list.get('status')) ?? ''
  const page = usePage<Reading>('monitoring', { page: list.page, pageSize: list.pageSize, search, status }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('monitoring/summary')
  const clear = () => list.clear('search', 'status')
  // The older of the two, so the time holds for the list and the totals.
  const updated = Math.min(useLoadedAt(page.items), useLoadedAt(counts))

  return <>
    <PageHeader title="Sensor monitoring" actions={<>
      <span role="status" className="updated figures">{!!updated && 'Updated ' + formatTime(updated)}</span>
      <Button icon="refresh" onClick={() => { page.reload(); reload() }}>Refresh</Button>
    </>} />
    <Metrics label="Readings by status" active={status} error={error} retry={reload} onSelect={value => list.change({ status: value })} items={[
      { key: '', label: 'All readings', value: counts?.total },
      { key: 'Exceeded', label: 'Alerts', value: counts?.exceeded, tone: 'danger' },
      { key: 'WithinThreshold', label: 'Within threshold', value: counts?.withinThreshold, tone: 'good' },
    ]} />
    <ListPanel label="Reading list">
      <div className="toolbar">
        <SearchField label="Search readings" placeholder="Equipment or sensor" value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Status" value={status} options={[['', 'All readings'], ...statuses.map(value => [value, statusLabel(value)] as const)]}
          onChange={value => list.change({ status: value })} />
        {(search || status) && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      <ListBody label="readings" page={page} empty={search || status
        ? <EmptyState title={status === 'Exceeded' && !search ? 'No alerts' : 'No readings match'} action={<Button onClick={clear}>Clear filters</Button>}>
          {search ? 'Try another equipment name, tag or sensor.' : 'No reading has this status right now.'}
        </EmptyState>
        : <EmptyState title="No sensor readings yet">
          Readings appear here after the sensors are set up and the simulation has run.
        </EmptyState>}>
        <DataTable caption="Sensor readings" rows={page.items ?? []} busy={page.busy} rowKey={item => item.readingId} columns={[
          { header: 'Sensor', kind: 'title', width: '24%', cell: item =>
            <button type="button" className="row-button" aria-haspopup="dialog" onClick={() => setOpen(item)}>
              <UserText>{item.sensorType}</UserText><span className="visually-hidden">, open details of reading {item.readingId}</span>
            </button> },
          { header: 'Equipment', cell: item => <span><AssetTag>{item.assetTag}</AssetTag><span className="row-note"><UserText>{item.equipmentName}</UserText></span></span> },
          { header: 'Reading', width: '10rem', cell: item => <span><Measure value={item.value} unit={item.unit} />
            <ThresholdMeter value={item.value} threshold={item.thresholdValue} exceeded={!!item.alert} />
            <span className="row-note">Threshold <Measure value={item.thresholdValue} unit={item.unit} /></span></span> },
          { header: 'Recorded', width: '11rem', cell: item => <DateTime value={item.recordedAt} /> },
          { header: 'Status', width: '10rem', cell: item => <StatusBadge status={statusOf(!!item.alert)} /> },
        ]} />
        <Pagination label="Reading" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
    {open && <ReadingDetails reading={open} close={() => setOpen(undefined)} />}
  </>
}

// The equipment page shows this to administrators and supervisors only. The server enforces the same rule.
export function EquipmentSensors({ equipmentId, assetTag }: { equipmentId: number; assetTag: string }) {
  const { record: sensors, error, reload } = useRecord<Sensor[]>('monitoring/equipment/' + equipmentId)
  return <Panel title="Sensors" actions={!!sensors?.length && <a href={'#monitoring?search=' + encodeURIComponent(assetTag)}>View readings</a>}>
    {error ? <LoadError message={error} retry={reload} /> : !sensors ? <Skeleton label="sensors" rows={2} />
      : !sensors.length ? <Empty>No sensors are set up for this equipment</Empty>
        : <dl className="facts sensors">{sensors.map(sensor => <div key={sensor.sensorId}>
          <dt>{sensor.sensorType}</dt>
          {sensor.latestValue === null ? <dd><Empty>No reading yet</Empty></dd> : <>
            <dd><Measure value={sensor.latestValue} unit={sensor.unit} /></dd>
            <dd>
              <StatusBadge status={statusOf(!!sensor.latestExceeded)} />
              <ThresholdMeter value={sensor.latestValue} threshold={sensor.thresholdValue} exceeded={!!sensor.latestExceeded} />
            </dd>
          </>}
          <dd><p className="field-hint">
            Threshold <Measure value={sensor.thresholdValue} unit={sensor.unit} />
            {sensor.latestRecordedAt && <><br />Recorded <DateTime value={sensor.latestRecordedAt} /></>}
            {!sensor.isActive && <><br />This sensor is inactive</>}
          </p></dd>
        </div>)}</dl>}
  </Panel>
}

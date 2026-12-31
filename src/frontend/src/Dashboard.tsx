import { Fragment, type ReactNode } from 'react'
import { useAuth } from './Auth'
import { useCounts } from './Pages'
import { DowntimePanel } from './Reports'
import { LinkButton } from './ui/Button'
import { Columns, Dial, Donut, type Part } from './ui/Charts'
import { Metrics, PageHeader, Panel, type Metric } from './ui/Data'
import { LoadError, Skeleton } from './ui/Feedback'
import { AssetTag, DateLeaf, DateTime, formatNumber, RecordId, StatusBadge, UserText } from './ui/Format'
import { Icon, type IconName } from './ui/Icon'

interface Summary {
  equipment: { total: number; operational: number; underMaintenance: number; outOfService: number }
  requests: { total: number; pending: number; approved: number; rejected: number }
  workOrders: { total: number; assigned: number; inProgress: number; completed: number; reviewed: number }
  schedules: { total: number; overdue: number; upcoming: number; inactive: number }
  pendingRequests: { requestId: number; assetTag: string; equipmentName: string; waitingSince: string }[]
  dueSchedules: { scheduleId: number; assetTag: string; equipmentName: string; task: string; nextDueDate: string; status: 'Overdue' | 'Upcoming' }[]
  recentWork: { workOrderId: number; assetTag: string; equipmentName: string; source: string; completedAt: string }[]
  recentAlerts: { alertId: number; assetTag: string; equipmentName: string; message: string; generatedAt: string }[]
}

type Status = Metric & Part

// One module of the board: a chart and the totals behind it. The section is set only for a list that the role can open.
function Bay({ title, icon, section, items, chart, loading }: {
  title: string
  icon: IconName
  section?: string
  items: Status[]
  chart: ReactNode
  loading: boolean
}) {
  return <section className="bay">
    <h2><Icon name={icon} />{title}</h2>
    {/* The chart starts again when its data arrives, so its opening motion shows the real values. */}
    <Fragment key={String(loading)}>{chart}</Fragment>
    <Metrics label={title} items={items} bar={false} href={section ? key => '#' + section + '?status=' + key : undefined} />
  </section>
}

const Total = ({ value }: { value?: number }) => value === undefined ? null : <><b>{formatNumber(value)}</b> in total</>

// Before the data arrives, the board shows its modules and labels without values.
function Board({ data, supervisor }: { data?: Summary; supervisor: boolean }) {
  const open = (section: string) => supervisor ? section : undefined
  const equipment: Status[] = [
    { key: 'Operational', label: 'Operational', value: data?.equipment.operational, tone: 'good' },
    { key: 'UnderMaintenance', label: 'Under maintenance', value: data?.equipment.underMaintenance, tone: 'caution' },
    { key: 'OutOfService', label: 'Out of service', value: data?.equipment.outOfService, tone: 'danger', alert: true },
  ]
  const requests: Status[] = [
    { key: 'Pending', label: 'Pending', value: data?.requests.pending, tone: 'caution', alert: true },
    { key: 'Approved', label: 'Approved', value: data?.requests.approved, tone: 'good' },
    { key: 'Rejected', label: 'Rejected', value: data?.requests.rejected, tone: 'danger' },
  ]
  const orders: Status[] = [
    { key: 'Assigned', label: 'Assigned', value: data?.workOrders.assigned, tone: 'quiet' },
    { key: 'InProgress', label: 'In progress', value: data?.workOrders.inProgress, tone: 'caution' },
    { key: 'Completed', label: 'To review', value: data?.workOrders.completed, tone: 'good' },
    { key: 'Reviewed', label: 'Reviewed', value: data?.workOrders.reviewed, tone: 'quiet' },
  ]
  const schedules: Status[] = [
    { key: 'Overdue', label: 'Overdue', value: data?.schedules.overdue, tone: 'danger', alert: true },
    { key: 'Upcoming', label: 'Upcoming', value: data?.schedules.upcoming, tone: 'good' },
    { key: 'Inactive', label: 'Inactive', value: data?.schedules.inactive, tone: 'quiet' },
  ]
  return <div className="board"><div className="board-bays">
    <Bay title="Equipment" icon="equipment" section="equipment" items={equipment} loading={!data} chart={<Dial parts={equipment} unit="machine">
      {data && <><b>{formatNumber(data.equipment.operational)}</b> of {formatNumber(data.equipment.total)} operational</>}
    </Dial>} />
    <Bay title="Maintenance requests" icon="requests" section={open('requests')} items={requests} loading={!data}
      chart={<Donut parts={requests}><Total value={data?.requests.total} /></Donut>} />
    <Bay title="Work orders" icon="wrench" section={open('work-orders')} items={orders} loading={!data}
      chart={<Columns parts={orders}><Total value={data?.workOrders.total} /></Columns>} />
    <Bay title="Preventive maintenance" icon="calendar" section={open('schedules')} items={schedules} loading={!data}
      chart={<Donut parts={schedules}><Total value={data?.schedules.total} /></Donut>} />
  </div></div>
}

function Brief({ title, empty, actions, className, children }: {
  title: string
  empty: string
  actions?: ReactNode
  className?: string
  children: ReactNode[]
}) {
  return <Panel title={title} actions={actions} className={className}>
    {children.length ? <ul className="brief">{children}</ul> : <p className="brief-empty">{empty}</p>}
  </Panel>
}

function BriefRow({ lead, href, title, tag, detail, side }: {
  lead: ReactNode
  href?: string
  title: ReactNode
  tag: string
  detail?: ReactNode
  side: ReactNode
}) {
  return <li>
    <div className="brief-lead">{lead}</div>
    <div className="brief-text">
      {href ? <a className="row-title" href={href}>{title}</a> : <strong>{title}</strong>}
      <p><AssetTag>{tag}</AssetTag> {detail}</p>
    </div>
    <div className="brief-side">{side}</div>
  </li>
}

const When = ({ label, value }: { label: string; value: string }) =>
  <><span className="brief-label">{label}</span><DateTime value={value} /></>

function Briefs({ data, supervisor }: { data: Summary; supervisor: boolean }) {
  const link = (section: string, id: number) => supervisor ? '#' + section + '/' + id : undefined
  const requests = <Brief key="requests" title="Requests waiting longest" empty="No request is waiting for a decision." className="beside-board">
    {data.pendingRequests.map(item => <BriefRow key={item.requestId} href={link('requests', item.requestId)}
      lead={<RecordId>{item.requestId}</RecordId>} title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag}
      side={<When label="Waiting since" value={item.waitingSince} />} />)}
  </Brief>
  const schedules = <Brief key="schedules" title="Next scheduled maintenance" empty="No active schedule.">
    {data.dueSchedules.map(item => <BriefRow key={item.scheduleId} href={link('schedules', item.scheduleId)}
      lead={<DateLeaf value={item.nextDueDate} tone={item.status === 'Overdue' ? 'danger' : 'quiet'} />}
      title={<UserText>{item.task}</UserText>} tag={item.assetTag} detail={<UserText>{item.equipmentName}</UserText>}
      side={<StatusBadge status={item.status} />} />)}
  </Brief>
  const results = <div key="results" className="dashboard-stack">
    <Brief title="Recently completed work" empty="No work has been completed yet.">
      {data.recentWork.map(item => <BriefRow key={item.workOrderId} href={link('work-orders', item.workOrderId)}
        lead={<RecordId>{item.workOrderId}</RecordId>} title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag}
        detail={item.source} side={<When label="Completed" value={item.completedAt} />} />)}
    </Brief>
    <DowntimePanel />
  </div>
  const alerts = <Brief key="alerts" title="Latest sensor alerts" empty="No sensor alert yet."
    actions={<a href="#monitoring?status=Exceeded">View alerts</a>}>
    {data.recentAlerts.map(item => <BriefRow key={item.alertId}
      lead={<span className="leaf tone-danger"><Icon name="gauge" size={24} /></span>} title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag}
      detail={<UserText>{item.message}</UserText>} side={<When label="Alert created" value={item.generatedAt} />} />)}
  </Brief>
  // Supervisors start with the work that waits for them. Administrators start with alerts and results.
  return supervisor ? [requests, schedules, alerts, results] : [alerts, results, schedules, requests]
}

export function Dashboard() {
  // Administrators read the totals. Requests, work orders and schedules open for supervisors only (BR-12).
  const supervisor = useAuth().user?.role === 'Supervisor'
  const { counts: data, error, reload } = useCounts<Summary>('dashboard')

  return <>
    <PageHeader title="Dashboard" actions={<LinkButton icon="report" href="#reports">Reports</LinkButton>} />
    {error ? <div className="list"><LoadError message={error} retry={reload} /></div>
      : <div className="dashboard">
        <Board data={data} supervisor={supervisor} />
        {data ? <Briefs data={data} supervisor={supervisor} /> : <div className="panel dashboard-wait"><Skeleton label="dashboard" rows={5} /></div>}
      </div>}
  </>
}

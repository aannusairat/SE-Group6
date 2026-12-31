import type { ReactNode } from 'react'
import { useAuth } from './Auth'
import { useCounts } from './Pages'
import { LinkButton } from './ui/Button'
import { Metrics, PageHeader, Panel, type Metric } from './ui/Data'
import { LoadError, Skeleton } from './ui/Feedback'
import { AssetTag, CalendarDate, DateTime, formatNumber, RecordId, StatusBadge, UserText } from './ui/Format'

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

// The section is set only for a list that the role can open.
function Overview({ title, total, section, items }: { title: string; total: number; section?: string; items: Metric[] }) {
  return <section className="overview">
    <header><h2>{title}</h2><span>{formatNumber(total)} in total</span></header>
    <Metrics label={title} items={items} href={section ? key => '#' + section + '?status=' + key : undefined} />
  </section>
}

function Brief({ title, empty, actions, children }: { title: string; empty: string; actions?: ReactNode; children: ReactNode[] }) {
  return <Panel title={title} actions={actions}>
    {children.length ? <ul className="brief">{children}</ul> : <p className="brief-empty">{empty}</p>}
  </Panel>
}

function BriefRow({ href, title, tag, detail, side }: { href?: string; title: ReactNode; tag: string; detail: ReactNode; side: ReactNode }) {
  return <li>
    <div>
      {href ? <a className="row-title" href={href}>{title}</a> : <strong>{title}</strong>}
      <p><AssetTag>{tag}</AssetTag> {detail}</p>
    </div>
    <div className="brief-side">{side}</div>
  </li>
}

export function Dashboard() {
  // Administrators read the totals. Requests, work orders and schedules open for supervisors only (BR-12).
  const supervisor = useAuth().user?.role === 'Supervisor'
  const { counts: data, error, reload } = useCounts<Summary>('dashboard')
  const open = (section: string) => supervisor ? section : undefined
  const link = (section: string, id: number) => supervisor ? '#' + section + '/' + id : undefined

  return <>
    <PageHeader title="Dashboard" actions={<LinkButton icon="report" href="#reports">Reports</LinkButton>} />
    {error ? <div className="list"><LoadError message={error} retry={reload} /></div>
      : !data ? <div className="list"><Skeleton label="dashboard" rows={8} /></div> : <>
        <div className="overviews">
          <Overview title="Equipment" total={data.equipment.total} section="equipment" items={[
            { key: 'Operational', label: 'Operational', value: data.equipment.operational, tone: 'good' },
            { key: 'UnderMaintenance', label: 'Under maintenance', value: data.equipment.underMaintenance, tone: 'caution' },
            { key: 'OutOfService', label: 'Out of service', value: data.equipment.outOfService, tone: 'danger' },
          ]} />
          <Overview title="Maintenance requests" total={data.requests.total} section={open('requests')} items={[
            { key: 'Pending', label: 'Pending', value: data.requests.pending, tone: 'caution' },
            { key: 'Approved', label: 'Approved', value: data.requests.approved, tone: 'good' },
            { key: 'Rejected', label: 'Rejected', value: data.requests.rejected, tone: 'danger' },
          ]} />
          <Overview title="Work orders" total={data.workOrders.total} section={open('work-orders')} items={[
            { key: 'Assigned', label: 'Assigned', value: data.workOrders.assigned, tone: 'quiet' },
            { key: 'InProgress', label: 'In progress', value: data.workOrders.inProgress, tone: 'caution' },
            { key: 'Completed', label: 'Completed', value: data.workOrders.completed, tone: 'good' },
            { key: 'Reviewed', label: 'Reviewed', value: data.workOrders.reviewed, tone: 'quiet' },
          ]} />
          <Overview title="Preventive maintenance" total={data.schedules.total} section={open('schedules')} items={[
            { key: 'Overdue', label: 'Overdue', value: data.schedules.overdue, tone: 'danger' },
            { key: 'Upcoming', label: 'Upcoming', value: data.schedules.upcoming, tone: 'good' },
            { key: 'Inactive', label: 'Inactive', value: data.schedules.inactive, tone: 'quiet' },
          ]} />
        </div>
        <div className="briefs">
          <Brief title="Requests waiting longest" empty="No request is waiting for a decision.">
            {data.pendingRequests.map(item => <BriefRow key={item.requestId} href={link('requests', item.requestId)}
              title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag} detail={<RecordId>{item.requestId}</RecordId>}
              side={<><span className="brief-label">Waiting since</span><DateTime value={item.waitingSince} /></>} />)}
          </Brief>
          <Brief title="Next scheduled maintenance" empty="No active schedule.">
            {data.dueSchedules.map(item => <BriefRow key={item.scheduleId} href={link('schedules', item.scheduleId)}
              title={<UserText>{item.task}</UserText>} tag={item.assetTag} detail={<UserText>{item.equipmentName}</UserText>}
              side={<><StatusBadge status={item.status} /><CalendarDate value={item.nextDueDate} /></>} />)}
          </Brief>
          <Brief title="Recently completed work" empty="No work has been completed yet.">
            {data.recentWork.map(item => <BriefRow key={item.workOrderId} href={link('work-orders', item.workOrderId)}
              title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag}
              detail={<>{item.source} <RecordId>{item.workOrderId}</RecordId></>}
              side={<><span className="brief-label">Completed</span><DateTime value={item.completedAt} /></>} />)}
          </Brief>
          <Brief title="Latest sensor alerts" empty="No sensor alert yet." actions={<a href="#monitoring?status=Exceeded">View alerts</a>}>
            {data.recentAlerts.map(item => <BriefRow key={item.alertId}
              title={<UserText>{item.equipmentName}</UserText>} tag={item.assetTag} detail={<UserText>{item.message}</UserText>}
              side={<><span className="brief-label">Alert created</span><DateTime value={item.generatedAt} /></>} />)}
          </Brief>
        </div>
      </>}
  </>
}

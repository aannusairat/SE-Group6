import { useCounts } from './Pages'
import { Meter } from './ui/Charts'
import { DataTable, Facts, PageHeader, Panel } from './ui/Data'
import { EmptyState, LoadError, Skeleton } from './ui/Feedback'
import { AssetTag, duration, Downtime, Empty, formatNumber, Money, UserText } from './ui/Format'

interface Durations { count: number; averageSeconds: number | null; longestSeconds: number | null }
interface Totals { completedOrders: number; shutdowns: number; downtimeSeconds: number; partsCost: number; otherCost: number; totalCost: number }
interface Report {
  firstResponse: Durations
  reviewCycles: Durations
  unansweredRequests: number
  corrective: Totals
  preventive: Totals
  mostDowntime: { equipmentId: number; assetTag: string; equipmentName: string; correctiveSeconds: number; preventiveSeconds: number }[]
}

const time = (seconds: number | null) => seconds === null ? <Empty>No decisions yet</Empty> : duration(seconds)

function Responses({ title, hint, counted, value }: { title: string; hint: string; counted: string; value: Durations }) {
  return <Panel title={title}>
    <Facts figures items={[['Average', time(value.averageSeconds)], ['Longest', time(value.longestSeconds)], [counted, formatNumber(value.count)]]} />
    <p className="field-hint">{hint}</p>
  </Panel>
}

// The bar compares the figures of one table or list. An empty bar means zero.
const share = (value: number, all: number[]) => value && value / Math.max(...all)

const kinds = [['Corrective', 'correctiveSeconds', 'series-1'], ['Preventive', 'preventiveSeconds', 'series-2']] as const

// The ranking for the dashboard. It loads on its own, so the rest of the page never waits for it.
// The API returns at most five rows, so the skeleton has five.
export function DowntimePanel() {
  const { counts: report, error, reload } = useCounts<Report>('reports')
  const rows = report?.mostDowntime ?? []
  const total = (row: typeof rows[number]) => row.correctiveSeconds + row.preventiveSeconds
  return <Panel title="Equipment with the most downtime" actions={<a href="#reports">View reports</a>}>
    {error ? <LoadError message={error} retry={reload} /> : !report ? <Skeleton label="downtime" rows={5} />
      : !rows.length ? <p className="brief-empty">No downtime recorded.</p>
      : <ol className="ranking">{rows.map(row => {
        const parts = kinds.filter(([, seconds]) => row[seconds] > 0)
        return <li key={row.equipmentId}>
          <span><a className="row-title" href={'#equipment/' + row.equipmentId}><UserText>{row.equipmentName}</UserText></a> <AssetTag>{row.assetTag}</AssetTag></span>
          <Downtime seconds={total(row)} />
          <span className="ranking-bar" aria-hidden="true" style={{ width: share(total(row), rows.map(total)) * 100 + '%' }}>
            {parts.map(([name, seconds, series]) => <i key={name} className={series} style={{ flexGrow: row[seconds] }} />)}
          </span>
          <p>{parts.map(([name, seconds, series]) => <span key={name}><i className={'mark ' + series} />{name} {duration(row[seconds])}</span>)}</p>
        </li>
      })}</ol>}
  </Panel>
}

export function Reports() {
  const { counts: report, error, reload } = useCounts<Report>('reports')
  if (!report) return <>
    <PageHeader title="Reports" />
    <div className="list">{error ? <LoadError message={error} retry={reload} /> : <Skeleton label="reports" rows={8} />}</div>
  </>

  const { mostDowntime } = report
  const downtimes = mostDowntime.flatMap(row => [row.correctiveSeconds, row.preventiveSeconds])
  const sources = [{ key: 1, name: 'Corrective', ...report.corrective }, { key: 2, name: 'Preventive', ...report.preventive }]
  return <>
    <PageHeader title="Reports" />
    <div className="reports">
      <Responses title="First response" counted="Requests answered" value={report.firstResponse}
        hint="From submission to the first decision. Reopening a request does not change it." />
      <Responses title="Review cycles" counted="Cycles decided" value={report.reviewCycles}
        hint={'From submission or reopening to its decision. ' + (report.unansweredRequests === 1 ? '1 request is' : formatNumber(report.unansweredRequests) + ' requests are')
          + ' still waiting and not included.'} />
    </div>
    <section className="list" aria-labelledby="by-source">
      <header className="list-head"><h2 id="by-source">Downtime and cost by type of work</h2>
        <p>Completed work orders only. Downtime is the time the equipment was actually stopped.</p></header>
      <DataTable caption="Downtime and cost by type of work" rows={sources} busy={false} rowKey={row => row.key} columns={[
        { header: 'Type', kind: 'title', cell: row => <strong>{row.name}</strong> },
        { header: 'Completed', cell: row => formatNumber(row.completedOrders) },
        { header: 'Shutdowns', cell: row => formatNumber(row.shutdowns) },
        { header: 'Downtime', cell: row => <span><Downtime seconds={row.downtimeSeconds} />
          <Meter share={share(row.downtimeSeconds, sources.map(source => source.downtimeSeconds))} /></span> },
        { header: 'Spare parts', cell: row => <Money>{row.partsCost}</Money> },
        { header: 'Other cost', cell: row => <Money>{row.otherCost}</Money> },
        { header: 'Total cost', cell: row => <span><strong><Money>{row.totalCost}</Money></strong>
          <Meter share={share(row.totalCost, sources.map(source => source.totalCost))} /></span> },
      ]} />
    </section>
    <section className="list" aria-labelledby="most-downtime">
      <header className="list-head"><h2 id="most-downtime">Equipment with the most downtime</h2></header>
      {mostDowntime.length ? <DataTable caption="Equipment with the most downtime" rows={mostDowntime} busy={false}
        rowKey={row => row.equipmentId} columns={[
          { header: 'Asset tag', width: '10rem', cell: row => <AssetTag>{row.assetTag}</AssetTag> },
          { header: 'Name', kind: 'title', cell: row => <a className="row-title" href={'#equipment/' + row.equipmentId}><UserText>{row.equipmentName}</UserText></a> },
          { header: 'Corrective', cell: row => <span><Downtime seconds={row.correctiveSeconds} />
            <Meter share={share(row.correctiveSeconds, downtimes)} /></span> },
          { header: 'Preventive', cell: row => <span><Downtime seconds={row.preventiveSeconds} />
            <Meter share={share(row.preventiveSeconds, downtimes)} /></span> },
        ]} /> : <EmptyState title="No downtime recorded">Completed work has not stopped any equipment.</EmptyState>}
    </section>
  </>
}

import { useCounts } from './Pages'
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
    <Facts items={[['Average', time(value.averageSeconds)], ['Longest', time(value.longestSeconds)], [counted, formatNumber(value.count)]]} />
    <p className="field-hint">{hint}</p>
  </Panel>
}

export function Reports() {
  const { counts: report, error, reload } = useCounts<Report>('reports')
  if (!report) return <>
    <PageHeader title="Reports" />
    <div className="list">{error ? <LoadError message={error} retry={reload} /> : <Skeleton label="reports" rows={8} />}</div>
  </>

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
        { header: 'Downtime', cell: row => <Downtime seconds={row.downtimeSeconds} /> },
        { header: 'Spare parts', cell: row => <Money>{row.partsCost}</Money> },
        { header: 'Other cost', cell: row => <Money>{row.otherCost}</Money> },
        { header: 'Total cost', cell: row => <strong><Money>{row.totalCost}</Money></strong> },
      ]} />
    </section>
    <section className="list" aria-labelledby="most-downtime">
      <header className="list-head"><h2 id="most-downtime">Equipment with the most downtime</h2></header>
      {report.mostDowntime.length ? <DataTable caption="Equipment with the most downtime" rows={report.mostDowntime} busy={false}
        rowKey={row => row.equipmentId} columns={[
          { header: 'Asset tag', width: '10rem', cell: row => <AssetTag>{row.assetTag}</AssetTag> },
          { header: 'Name', kind: 'title', cell: row => <a className="row-title" href={'#equipment/' + row.equipmentId}><UserText>{row.equipmentName}</UserText></a> },
          { header: 'Corrective', cell: row => <Downtime seconds={row.correctiveSeconds} /> },
          { header: 'Preventive', cell: row => <Downtime seconds={row.preventiveSeconds} /> },
        ]} /> : <EmptyState title="No downtime recorded">Completed work has not stopped any equipment.</EmptyState>}
    </section>
  </>
}

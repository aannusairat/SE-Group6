import { useState, type FormEvent } from 'react'
import { ApiError, errorMessage } from './api'
import { useAuth } from './Auth'
import { ListBody, ListPanel, RecordPage, usePage, useRecord } from './Pages'
import { useListState, useRouter, useUnsaved } from './router'
import { Button, LinkButton } from './ui/Button'
import { DataTable, Facts, PageHeader, Pagination, Panel, SearchField } from './ui/Data'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { TextField, useForm } from './ui/Form'
import { Money, UserText } from './ui/Format'
import { cost, text, trimText } from './ui/validate'

interface Part {
  sparePartId: number
  version: number
  name: string
  description: string | null
  unitPrice: number | null
  stockQuantity: number
}

function SparePartList() {
  const admin = useAuth().user?.role === 'Administrator'
  const list = useListState()
  const search = list.get('search')
  const page = usePage<Part>('spare-parts', { page: list.page, pageSize: list.pageSize, search }, list.setPage)
  return <>
    <PageHeader title="Spare parts" actions={admin && <LinkButton kind="primary" icon="plus" href="#spare-parts/new">Register spare part</LinkButton>} />
    <ListPanel label="Spare part inventory">
      <div className="toolbar"><SearchField label="Search spare parts" placeholder="Name or description" value={search}
        onSearch={value => list.change({ search: value })} /></div>
      <ListBody label="spare parts" page={page} empty={search
        ? <EmptyState title="No spare parts match">Try another name or description.</EmptyState>
        : <EmptyState title="No spare parts registered" action={admin && <LinkButton kind="primary" icon="plus" href="#spare-parts/new">Register spare part</LinkButton>}>
          {admin ? 'Add the parts your technicians use for maintenance.' : 'An administrator manages the spare part inventory.'}
        </EmptyState>}>
        <DataTable caption="Spare parts" rows={page.items ?? []} busy={page.busy} rowKey={row => row.sparePartId} columns={[
          { header: 'Part', kind: 'title', cell: row => <a className="row-title" href={'#spare-parts/' + row.sparePartId}><UserText>{row.name}</UserText>
            {row.description && <span className="row-note clamp"><UserText>{row.description}</UserText></span>}</a> },
          { header: 'Available quantity', width: '11rem', cell: row => row.stockQuantity.toLocaleString('en') },
          { header: 'Unit price', width: '10rem', cell: row => row.unitPrice === null ? '—' : <Money>{row.unitPrice}</Money> },
          { header: 'Actions', kind: 'actions', width: admin ? '11rem' : '7rem', cell: row => <span className="row-actions">
            {admin && <LinkButton small kind="quiet" icon="edit" href={'#spare-parts/' + row.sparePartId + '/edit'} label={'Edit ' + row.name}>Edit</LinkButton>}
            <LinkButton small kind="quiet" icon="eye" href={'#spare-parts/' + row.sparePartId} label={'Details for ' + row.name}>Details</LinkButton>
          </span> },
        ]} />
        <Pagination label="Spare part" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
  </>
}

function PartForm({ item, back }: { item?: Part; back: { href: string; label: string } }) {
  const { request } = useAuth()
  const { navigate } = useRouter()
  const toast = useToast()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const form = useForm({ name: item?.name ?? '', description: item?.description ?? '', unitPrice: String(item?.unitPrice ?? '0'),
    stockQuantity: String(item?.stockQuantity ?? '0') }, {
    name: text('the part name', 150, { required: true }), description: text('the description', 2000, { multiline: true }),
    unitPrice: cost, stockQuantity: value => /^\d{1,10}$/.test(trimText(value)) && Number(trimText(value)) <= 2147483647
      ? '' : 'Enter a whole quantity of 0 or more.',
  })
  useUnsaved(form.dirty)
  const { values } = form

  async function save(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (!form.validate()) return
    setBusy(true)
    const changes = { name: trimText(values.name), description: trimText(values.description) || null,
      unitPrice: Number(trimText(values.unitPrice)), stockQuantity: Number(trimText(values.stockQuantity)) }
    try {
      if (item) await request('spare-parts/' + item.sparePartId, 'PUT', { ...changes, expectedVersion: item.version })
      else await request('spare-parts', 'POST', changes)
      toast(item ? item.name + ' updated.' : 'Spare part registered.')
      navigate(item ? 'spare-parts/' + item.sparePartId : 'spare-parts', { saved: true, replace: !item })
    } catch (reason) {
      const uncertain = !item && (!(reason instanceof ApiError) || reason.status >= 500)
      setError(uncertain ? 'The registration may have completed. Check the spare parts list before trying again.'
        : reason instanceof ApiError && reason.status === 409
          ? 'This part changed in another session. Return to the list and open it again.' : errorMessage(reason))
      setBusy(false)
    }
  }

  return <>
    <PageHeader back={back} title={item ? 'Edit spare part' : 'Register spare part'} />
    <Notice>{error}</Notice>
    <form className="form panel" noValidate onSubmit={save}>
      <fieldset disabled={busy}>
        <div className="fields">
          <TextField {...form.field('name')} label="Part name" />
          <TextField {...form.field('description')} label="Description" rows={3} limit={2000} optional />
          <TextField {...form.field('unitPrice')} label="Unit price (JOD)" inputMode="decimal" hint="Prices may have up to three decimal places." />
          <TextField {...form.field('stockQuantity')} label="Available quantity" inputMode="numeric" />
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy}>{item ? 'Save changes' : 'Register spare part'}</Button>
          <Button onClick={() => navigate(back.href)}>Cancel</Button>
        </div>
      </fieldset>
    </form>
  </>
}

function PartRecord({ id, editing }: { id: string; editing: boolean }) {
  const admin = useAuth().user?.role === 'Administrator'
  const source = useRecord<Part>('spare-parts', id)
  const { listHref } = useRouter()
  const back = editing ? { href: '#spare-parts/' + id, label: 'Spare part details' } : { href: listHref('spare-parts'), label: 'Spare parts' }
  return <RecordPage source={source} title={editing ? 'Edit spare part' : 'Spare part details'} name="spare part" back={back}>
    {item => editing ? <PartForm item={item} back={back} /> : <>
      <PageHeader back={back} title={<UserText>{item.name}</UserText>}
        actions={admin && <LinkButton kind="primary" icon="edit" href={'#spare-parts/' + id + '/edit'}>Edit spare part</LinkButton>} />
      <div className="columns">
        <Panel title="Inventory"><Facts items={[
          ['Available quantity', item.stockQuantity.toLocaleString('en')],
          ['Unit price', item.unitPrice === null ? 'Not available' : <Money>{item.unitPrice}</Money>],
        ]} /></Panel>
        <Panel title="Description"><UserText block>{item.description}</UserText></Panel>
      </div>
    </>}
  </RecordPage>
}

export function SpareParts() {
  const { user } = useAuth()
  const { path, listHref } = useRouter()
  const [, id, action] = path
  const admin = user?.role === 'Administrator'
  if (!id) return <SparePartList />
  if ((id === 'new' || action === 'edit') && !admin) return <><PageHeader title="No access to this page" back={{ href: listHref('spare-parts'), label: 'Spare parts' }} />
    <Notice>Only administrators can register or edit spare parts.</Notice></>
  if (id === 'new') return <PartForm back={{ href: listHref('spare-parts'), label: 'Spare parts' }} />
  return <PartRecord id={id} editing={action === 'edit'} />
}

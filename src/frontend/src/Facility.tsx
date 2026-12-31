import { useState, type FormEvent } from 'react'
import { errorMessage } from './api'
import { useAuth } from './Auth'
import { Conflict, isStale, saveRecord, type Difference } from './Conflict'
import { RecordPage, useRecord } from './Pages'
import { useMounted, useRouter, useUnsaved } from './router'
import { Button, LinkButton } from './ui/Button'
import { Facts, PageHeader, Panel } from './ui/Data'
import { Notice, useToast } from './ui/Feedback'
import { TextField, useForm } from './ui/Form'
import { EmailAddress, UserText } from './ui/Format'
import { email, text, trimText } from './ui/validate'

interface FacilityInfo {
  version: number
  name: string
  location: string
  description: string | null
  contactEmail: string | null
  contactPhone: string | null
}

const back = { href: '#facility', label: 'Facility' }

const draftOf = (facility: FacilityInfo) => ({
  name: facility.name, location: facility.location, contactEmail: facility.contactEmail ?? '',
  contactPhone: facility.contactPhone ?? '', description: facility.description ?? '',
})

function FacilityForm({ facility }: { facility: FacilityInfo }) {
  const { request } = useAuth()
  const { navigate } = useRouter()
  const mounted = useMounted()
  const toast = useToast()
  const [version, setVersion] = useState(facility.version)
  const [stale, setStale] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const form = useForm(draftOf(facility), {
    name: text('the facility name', 150, { required: true }), location: text('the location', 200, { required: true }),
    contactEmail: email(false), contactPhone: text('the contact phone', 30), description: text('the description', 2000, { multiline: true }),
  })
  useUnsaved(form.dirty)

  async function save(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (stale || !form.validate()) return
    setBusy(true)
    try {
      const values = Object.fromEntries(Object.entries(form.values).map(([name, value]) => [name, trimText(value)]))
      const { unchanged } = await saveRecord<FacilityInfo>(request, 'facility', version, values)
      toast(unchanged ? 'No changes to save. The facility is unchanged.' : 'Facility updated.', unchanged ? 'info' : 'success')
      if (mounted.current) navigate('facility', { saved: true })
    } catch (error) {
      if (isStale(error)) setStale(true)
      else setError(errorMessage(error))
      setBusy(false)
    }
  }

  const compare = (latest: FacilityInfo): Difference[] => ([
    ['Facility name', 'name'], ['Location', 'location'], ['Contact email', 'contactEmail'], ['Contact phone', 'contactPhone'], ['Description', 'description'],
  ] as const).map(([label, name]) => [label, draftOf(latest)[name], trimText(form.values[name])])

  return <>
    <PageHeader title="Edit facility" back={back} />
    <Notice>{error}</Notice>
    {stale && <Conflict<FacilityInfo> path="facility" compare={compare}
      keepDraft={latest => { setVersion(latest.version); form.rebase(draftOf(latest)); setStale(false) }}
      useSaved={latest => { setVersion(latest.version); form.reset(draftOf(latest)); setStale(false) }} />}
    <form className="form panel" noValidate onSubmit={save}>
      <fieldset disabled={busy}>
        <div className="fields">
          <TextField {...form.field('name')} label="Facility name" />
          <TextField {...form.field('location')} label="Location" />
          <TextField {...form.field('contactEmail')} label="Contact email" type="email" optional />
          <TextField {...form.field('contactPhone')} label="Contact phone" type="tel" optional />
          <TextField {...form.field('description')} label="Description" rows={4} limit={2000} optional />
        </div>
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={stale}>Save changes</Button>
          <Button onClick={() => navigate('facility')}>Cancel</Button>
        </div>
      </fieldset>
    </form>
  </>
}

export function Facility() {
  const { path } = useRouter()
  const source = useRecord<FacilityInfo>('facility')
  const editing = path[1] === 'edit'
  return <RecordPage source={source} title={editing ? 'Edit facility' : 'Facility'} name="facility" back={editing ? back : undefined}>
    {facility => editing ? <FacilityForm facility={facility} /> : <>
      <PageHeader title="Facility" actions={<LinkButton kind="primary" icon="edit" href="#facility/edit">Edit facility</LinkButton>} />
      <Panel>
        <Facts items={[
          ['Facility name', <UserText>{facility.name}</UserText>],
          ['Location', <UserText>{facility.location}</UserText>],
          ['Contact email', facility.contactEmail ? <EmailAddress>{facility.contactEmail}</EmailAddress> : <UserText>{null}</UserText>],
          ['Contact phone', facility.contactPhone ? <bdi dir="ltr" className="figures">{facility.contactPhone}</bdi> : <UserText>{null}</UserText>],
          ['Description', <UserText block>{facility.description}</UserText>, 'wide'],
        ]} />
      </Panel>
    </>}
  </RecordPage>
}

import { useState, type FormEvent } from 'react'
import { ApiError, errorMessage, roles, type User } from './api'
import { useAuth } from './Auth'
import { Conflict, isStale, saveRecord, type Difference } from './Conflict'
import { ListBody, ListPanel, RecordPage, useCounts, usePage, useRecord } from './Pages'
import { useListState, useMounted, useRouter, useUnsaved } from './router'
import { Avatar } from './Shell'
import { Button, IconButton, LinkButton } from './ui/Button'
import { DataTable, Facts, FilterSelect, Metrics, PageHeader, Pagination, Panel, SearchField } from './ui/Data'
import { ConfirmDialog } from './ui/Dialog'
import { EmptyState, Notice, useToast } from './ui/Feedback'
import { PasswordField, SelectField, TextField, useForm } from './ui/Form'
import { DateTime, EmailAddress, StatusBadge, UserText } from './ui/Format'
import { email, newPassword, text, trimText } from './ui/validate'

interface Counts { total: number; active: number; inactive: number }
const roleOptions = roles.map(role => [role, role] as const)

export function ProfileFacts({ user }: { user: User }) {
  return <Facts items={[
    ['Email', <EmailAddress>{user.email}</EmailAddress>],
    ['Status', <StatusBadge status={user.isActive ? 'Active' : 'Inactive'} />],
    ['Phone number', user.phoneNumber ? <bdi dir="ltr" className="figures">{user.phoneNumber}</bdi> : <UserText>{null}</UserText>],
    ['Specialization', <UserText>{user.specialization}</UserText>],
    ['Created', <DateTime value={user.createdAt} />],
    ['Last sign-in', <DateTime value={user.lastLoginAt} empty="Never" />],
  ]} />
}

// Deactivation and reactivation need confirmation wherever they start. Cancel changes nothing.
function AccountStateDialog({ user, close, saved, stale }: { user: User; close: () => void; saved: (user?: User) => void; stale?: () => void }) {
  const { request, refresh, user: current } = useAuth()
  const toast = useToast()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const own = user.userId === current?.userId
  const action = user.isActive ? 'Deactivate' : 'Reactivate'

  async function confirm() {
    setBusy(true)
    setError('')
    const path = 'users/' + user.userId
    try {
      await request<void>(path + '/' + action.toLowerCase(), 'POST', { expectedVersion: user.version })
      if (own) return await refresh('Your account was deactivated.')
      toast(user.fullName + (user.isActive ? ' was deactivated.' : ' was reactivated and must sign in again.'))
      saved(await request<User>(path).catch(() => undefined))
      close()
    } catch (error) {
      if (stale && isStale(error)) {
        close()
        return stale()
      }
      setError(isStale(error) ? 'This account changed after you opened it. Close this message, reload the page and check it first.' : errorMessage(error))
      setBusy(false)
    }
  }

  return <ConfirmDialog title={<>{action} <bdi>{user.fullName}</bdi>?</>} confirm={action + ' user'} danger={user.isActive}
    busy={busy} error={error} onConfirm={confirm} onCancel={close}>
    <p>{!user.isActive ? 'The account keeps its history and role. This user must sign in again.' : own
      ? 'This signs you out. Another active administrator must remain.'
      : 'This user loses access immediately. The account and its history are kept.'}</p>
  </ConfirmDialog>
}

function UserList() {
  const list = useListState()
  const toolbar = { search: list.get('search'), role: roles.find(role => role === list.get('role')) ?? '',
    active: ['true', 'false'].find(value => value === list.get('active')) ?? '' }
  const { search, role, active } = toolbar
  const page = usePage<User>('users', { page: list.page, pageSize: list.pageSize, search, role, isActive: active }, list.setPage)
  const { counts, error, reload } = useCounts<Counts>('users/summary')
  const [changing, setChanging] = useState<User>()
  const clear = () => list.clear('search', 'role', 'active')

  return <>
    <PageHeader title="Users" actions={<LinkButton kind="primary" icon="plus" href="#users/new">Add user</LinkButton>} />
    <Metrics label="Users by status" active={active} error={error} retry={reload} onSelect={value => list.change({ active: value })} items={[
      { key: '', label: 'All users', value: counts?.total },
      { key: 'true', label: 'Active', value: counts?.active, tone: 'good' },
      { key: 'false', label: 'Inactive', value: counts?.inactive, tone: 'quiet' },
    ]} />
    <ListPanel label="User list">
      <div className="toolbar">
        <SearchField label="Search users" placeholder="Search by name or email" value={search} onSearch={value => list.change({ search: value })} />
        <FilterSelect label="Role" value={role} options={[['', 'All roles'], ...roleOptions]} onChange={value => list.change({ role: value })} />
        {(search || role || active) && <Button kind="quiet" icon="close" onClick={clear}>Clear filters</Button>}
      </div>
      <ListBody label="users" page={page} empty={<EmptyState title="No users match" action={<Button onClick={clear}>Clear filters</Button>}>
        {search ? 'Try another name or email.' : 'No account has this role and status.'}
      </EmptyState>}>
        <DataTable caption="Users" rows={page.items ?? []} busy={page.busy} rowKey={user => user.userId} columns={[
          { header: 'Name', kind: 'title', cell: user => <span className="person"><Avatar name={user.fullName} /><span>
            <a className="row-title" href={'#users/' + user.userId}><UserText>{user.fullName}</UserText></a>
            <EmailAddress className="row-note">{user.email}</EmailAddress>
          </span></span> },
          { header: 'Role', width: '8.5rem', cell: user => user.role },
          { header: 'Status', width: '7.5rem', cell: user => <StatusBadge status={user.isActive ? 'Active' : 'Inactive'} /> },
          { header: 'Last sign-in', width: '10.5rem', cell: user => <DateTime value={user.lastLoginAt} empty="Never" /> },
          { header: 'Actions', kind: 'actions', width: '14rem', cell: user => <span className="row-actions">
            <LinkButton small kind="quiet" icon="edit" href={'#users/' + user.userId + '/edit'} label={'Edit ' + user.fullName}>Edit</LinkButton>
            <LinkButton small kind="quiet" icon="eye" href={'#users/' + user.userId} label={'Details for ' + user.fullName}>Details</LinkButton>
            <IconButton icon="power" className={user.isActive ? 'reject' : 'approve'} onClick={() => setChanging(user)}
              label={(user.isActive ? 'Deactivate ' : 'Reactivate ') + user.fullName} />
          </span> },
        ]} />
        <Pagination label="User" page={list.page} pageSize={list.pageSize} total={page.total} onPage={list.setPage} onPageSize={list.setPageSize} />
      </ListBody>
    </ListPanel>
    {changing && <AccountStateDialog user={changing} close={() => setChanging(undefined)} saved={() => { page.reload(); reload() }} />}
  </>
}

function UserDetails({ user, back, saved }: { user: User; back: { href: string; label: string }; saved: (user?: User) => void }) {
  const [changing, setChanging] = useState(false)
  return <>
    <PageHeader back={back} title="User details" actions={<>
      <Button icon="power" onClick={() => setChanging(true)}>{user.isActive ? 'Deactivate' : 'Reactivate'}</Button>
      <LinkButton kind="primary" icon="edit" href={'#users/' + user.userId + '/edit'}>Edit user</LinkButton>
    </>} />
    <Panel>
      <div className="profile-head"><Avatar name={user.fullName} large /><div><h2><UserText>{user.fullName}</UserText></h2><p>{user.role}</p></div></div>
      <ProfileFacts user={user} />
    </Panel>
    {changing && <AccountStateDialog user={user} close={() => setChanging(false)} saved={saved} />}
  </>
}

const draftOf = (user?: User) => ({
  fullName: user?.fullName ?? '', email: user?.email ?? '', role: user?.role ?? 'Technician' as string,
  phoneNumber: user?.phoneNumber ?? '', specialization: user?.specialization ?? '', password: '',
})

function UserForm({ user, back }: { user?: User; back: { href: string; label: string } }) {
  const { request, refresh, user: current } = useAuth()
  const { navigate, listHref } = useRouter()
  const mounted = useMounted()
  const toast = useToast()
  const [record, setRecord] = useState(user)
  const [stale, setStale] = useState(false)
  const [changing, setChanging] = useState(false)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const own = !!record && record.userId === current?.userId
  const form = useForm(draftOf(user), {
    fullName: text('the full name', 150, { required: true }), email: email(),
    phoneNumber: text('the phone number', 30), specialization: text('the specialization', 100), password: newPassword(!user),
  })
  useUnsaved(form.dirty)

  async function save(event: FormEvent) {
    event.preventDefault()
    setError('')
    if (stale || !form.validate()) return
    const { password, role, ...profile } = form.values
    const changes = { ...Object.fromEntries(Object.entries(profile).map(([name, value]) => [name, trimText(value) || null])),
      role, password: password || undefined }
    setBusy(true)
    try {
      if (record) {
        const path = 'users/' + record.userId
        if (own && role !== record.role) {
          await request<void>(path, 'PUT', { ...changes, expectedVersion: record.version })
          return await refresh('Your role changed. Sign in again.')
        }
        const { unchanged } = await saveRecord<User>(request, path, record.version, changes)
        toast(unchanged ? 'No changes to save. The account is unchanged.' : password ? 'User updated. The new password is active and old sessions have ended.' : 'User updated.', unchanged ? 'info' : 'success')
        if (mounted.current) navigate(path, { saved: true })
        if (own) await refresh()
      } else {
        await request<void>('users', 'POST', changes)
        toast(trimText(form.values.fullName) + ' can now sign in.')
        if (mounted.current) navigate(listHref('users'), { saved: true })
      }
    } catch (error) {
      if (isStale(error)) setStale(true)
      else if (error instanceof ApiError && error.status === 409 && !error.type) form.fail('email', error.message)
      else setError(errorMessage(error))
      setBusy(false)
    }
  }

  const compare = (latest: User): Difference[] => ([
    ['Full name', 'fullName'], ['Email', 'email'], ['Role', 'role'], ['Phone number', 'phoneNumber'], ['Specialization', 'specialization'],
  ] as const).map(([label, name]): Difference => [label, draftOf(latest)[name], trimText(form.values[name])])
    .concat(latest.isActive === record?.isActive ? [] : [['Status', latest.isActive ? 'Active' : 'Inactive', 'Not part of this form']])

  return <>
    <PageHeader back={back} title={record ? 'Edit user' : 'Add user'} status={record && <StatusBadge status={record.isActive ? 'Active' : 'Inactive'} />} />
    <Notice>{error}</Notice>
    {stale && record && <Conflict<User> path={'users/' + record.userId} compare={compare}
      keepDraft={latest => { setRecord(latest); form.rebase(draftOf(latest)); setStale(false) }}
      useSaved={latest => { setRecord(latest); form.reset(draftOf(latest)); setStale(false) }} />}
    <form className="form panel" noValidate onSubmit={save}>
      <fieldset disabled={busy}>
        <div className="fields">
          <TextField {...form.field('fullName')} label="Full name" />
          <TextField {...form.field('email')} label="Email" type="email" hint="Used to sign in." />
          <SelectField {...form.field('role')} label="Role" options={roleOptions}
            hint={own ? 'Changing your own role signs you out. Another active administrator must remain.' : 'The role sets what this user can see and do.'} />
          <TextField {...form.field('phoneNumber')} label="Phone number" type="tel" optional />
          <TextField {...form.field('specialization')} label="Specialization" optional />
          {!own && <PasswordField {...form.field('password')} label={record ? 'New password' : 'Password'} optional={!!record} autoComplete="new-password"
            hint={record ? 'Leave empty to keep the current password. A reset ends every session of this user.' : 'Use 12–128 characters.'} />}
        </div>
        {own && <p className="field-hint">Change your own password under <a href="#account/password">My account</a>.</p>}
        <div className="form-actions">
          <Button type="submit" kind="primary" busy={busy} disabled={stale}>{record ? 'Save changes' : 'Add user'}</Button>
          <Button onClick={() => navigate(back.href)}>Cancel</Button>
          {record && !stale && <Button kind="quiet" icon="power" onClick={() => setChanging(true)}>{record.isActive ? 'Deactivate' : 'Reactivate'}</Button>}
        </div>
      </fieldset>
    </form>
    {changing && record && <AccountStateDialog user={record} close={() => setChanging(false)}
      stale={() => setStale(true)}
      // Any other version means that someone else also saved.
      saved={latest => { if (latest?.version === record.version + 1) setRecord(latest); else setStale(true) }} />}
  </>
}

function UserRecord({ id, editing }: { id: string; editing: boolean }) {
  const source = useRecord<User>('users', id)
  const { listHref } = useRouter()
  const back = editing ? { href: '#users/' + id, label: 'User details' } : { href: listHref('users'), label: 'Users' }
  return <RecordPage source={source} title={editing ? 'Edit user' : 'User details'} name="user" back={back}>
    {user => editing ? <UserForm user={user} back={back} />
      : <UserDetails user={user} back={back} saved={latest => latest ? source.setRecord(latest) : source.reload()} />}
  </RecordPage>
}

export function Users() {
  const { path, listHref } = useRouter()
  const [, id, action] = path
  if (!id) return <UserList />
  if (id === 'new') return <UserForm back={{ href: listHref('users'), label: 'Users' }} />
  return <UserRecord id={id} editing={action === 'edit'} />
}

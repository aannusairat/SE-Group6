import { useEffect, useState, type ReactNode } from 'react'
import { Account } from './Account'
import { Activity } from './Activity'
import { errorMessage, type User } from './api'
import { AuthProvider, useAuth } from './Auth'
import { Dashboard } from './Dashboard'
import { Equipment } from './Equipment'
import { Facility } from './Facility'
import { Entry, Login } from './Login'
import { Monitoring } from './Monitoring'
import { Reports } from './Reports'
import { Requests } from './Requests'
import { RouterProvider, useRouter } from './router'
import { destinationFor, landing, Shell } from './Shell'
import { LinkButton } from './ui/Button'
import { PageHeader } from './ui/Data'
import { EmptyState, Notice, ToastProvider } from './ui/Feedback'
import { Schedules } from './Schedules'
import { SpareParts } from './SpareParts'
import { Users } from './Users'
import { WorkOrders } from './WorkOrders'

const pages: Partial<Record<string, () => ReactNode>> = {
  dashboard: Dashboard, reports: Reports, 'work-orders': WorkOrders, schedules: Schedules, 'spare-parts': SpareParts, monitoring: Monitoring, equipment: Equipment, requests: Requests, users: Users, activity: Activity, facility: Facility, account: Account,
}

function Workspace({ user }: { user: User }) {
  const { signOut } = useAuth()
  const { path, leave } = useRouter()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const home = landing[user.role]
  const section = path[0]
  const destination = destinationFor(user.role, section)
  const Page = pages[section]

  useEffect(() => { document.title = (destination?.label ?? 'Page unavailable') + ' | MMS' }, [destination])

  // Sign-out ends the session, so unsaved forms ask first.
  const end = () => leave(async () => {
    setBusy(true)
    setError('')
    try {
      await signOut()
      history.replaceState(null, '', '/')
    } catch (error) {
      setError(errorMessage(error))
      setBusy(false)
    }
  })

  return <Shell user={user} section={section} signOut={end} busy={busy}>
    <Notice>{error && 'Sign-out failed. ' + error}</Notice>
    {destination && Page ? <Page /> : <>
      <PageHeader title={Page ? 'No access to this page' : 'Page not found'} />
      <div className="list"><EmptyState title={Page ? 'You do not have access to this page.' : 'This page does not exist.'}
        action={<LinkButton kind="primary" href={'#' + home}>{'Go to ' + destinationFor(user.role, home)!.label.toLowerCase()}</LinkButton>}>
        {Page ? 'Your role is ' + user.role + '. Ask an administrator if you need this page.' : 'Check the address or use the navigation.'}
      </EmptyState></div>
    </>}
  </Shell>
}

function Session() {
  const { user } = useAuth()
  useEffect(() => { if (!user) document.title = 'Sign in | MMS' }, [user])
  // A new account starts with fresh lists, drafts and messages.
  return user ? <ToastProvider key={user.userId}><RouterProvider home={landing[user.role]}>
    <Workspace user={user} />
  </RouterProvider></ToastProvider> : <Login />
}

export function App() {
  if (location.protocol !== 'https:') return <Entry>
    <h1>Secure connection needed</h1>
    <Notice>Sign in requires HTTPS.</Notice>
    <a href="/status">Check the system status</a>
  </Entry>
  return <AuthProvider><Session /></AuthProvider>
}

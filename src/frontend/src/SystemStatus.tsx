import { useEffect, useState } from 'react'
import { Entry } from './Login'
import { Button } from './ui/Button'
import { StatusMark } from './ui/Format'

const messages = {
  checking: 'Checking the API and database…',
  healthy: 'The API and database are available.',
  unavailable: 'Unable to verify the API and database.',
}

export function SystemStatus() {
  const [status, setStatus] = useState<keyof typeof messages>('checking')

  useEffect(() => {
    document.title = 'System status | MMS'
    if (status !== 'checking') return

    const controller = new AbortController()
    const timeout = window.setTimeout(() => controller.abort(), 10000)

    async function checkHealth() {
      try {
        const response = await fetch('/api/health', { signal: controller.signal })
        const result: { status?: unknown } | null = response.ok ? await response.json() : null
        setStatus(result?.status === 'healthy' ? 'healthy' : 'unavailable')
      } catch {
        setStatus('unavailable')
      } finally {
        window.clearTimeout(timeout)
      }
    }

    void checkHealth()
    return () => {
      window.clearTimeout(timeout)
      controller.abort()
    }
  }, [status])

  return <Entry>
    <h1>System status</h1>
    <div className="entry-state" role="status">
      <StatusMark tone={status === 'healthy' ? 'good' : status === 'unavailable' ? 'danger' : 'quiet'}
        icon={status === 'healthy' ? 'check' : status === 'unavailable' ? 'close' : 'clock'} />
      <span>{messages[status]}</span>
    </div>
    <Button kind="primary" icon="refresh" aria-disabled={status === 'checking'}
      onClick={() => { if (status !== 'checking') setStatus('checking') }}>
      {status === 'unavailable' ? 'Try again' : 'Check again'}
    </Button>
    <p className="entry-help"><a href="/">Go to sign in</a></p>
  </Entry>
}

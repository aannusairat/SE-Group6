import { useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import 'bootstrap/dist/css/bootstrap.min.css'
import './status.css'

const messages = {
  checking: 'Checking the API and database…',
  healthy: 'The API and database are available.',
  unavailable: 'Unable to verify the API and database.',
}

function SystemStatus() {
  const [status, setStatus] = useState<keyof typeof messages>('checking')

  useEffect(() => {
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

  return (
    <main className="container d-flex align-items-center justify-content-center min-vh-100 py-4">
      <section className="status-panel bg-white shadow-sm rounded-4 p-4 p-sm-5">
        <p className="text-secondary fw-semibold mb-2">Maintenance Management System</p>
        <h1 className="h2 fw-bold mb-4">System status</h1>
        <div className="d-flex align-items-center gap-3 border-top pt-4" role="status">
          <span aria-hidden="true" className={`indicator ${status}`} />
          <span>{messages[status]}</span>
        </div>
        <button
          type="button"
          className="btn btn-primary mt-4"
          aria-disabled={status === 'checking'}
          onClick={() => {
            if (status !== 'checking') setStatus('checking')
          }}
        >
          {status === 'unavailable' ? 'Retry' : 'Check again'}
        </button>
      </section>
    </main>
  )
}

createRoot(document.getElementById('root')!).render(<SystemStatus />)

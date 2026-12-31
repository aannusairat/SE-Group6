import { createRoot } from 'react-dom/client'
import 'bootstrap/dist/css/bootstrap-reboot.min.css'
import './ui/tokens.css'
import './ui/components.css'
import './ui/dashboard.css'
import './ui/shell.css'
import { App } from './App'
import { SystemStatus } from './SystemStatus'

createRoot(document.getElementById('root')!).render(
  location.pathname === '/status' ? <SystemStatus /> : <App />,
)

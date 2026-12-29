import { createRoot } from 'react-dom/client'
import 'bootstrap/dist/css/bootstrap.min.css'
import { App } from './App'
import { SystemStatus } from './SystemStatus'
import './app.css'

createRoot(document.getElementById('root')!).render(
  location.pathname === '/status' ? <SystemStatus /> : <App />,
)

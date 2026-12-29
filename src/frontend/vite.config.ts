import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { readFileSync } from 'node:fs'

const certificate = process.env.MMS_DEV_CERT

export default defineConfig({
  plugins: [react()],
  server: {
    host: 'localhost',
    port: 5173,
    strictPort: true,
    cors: false,
    https: certificate ? {
      cert: readFileSync(certificate),
      key: readFileSync(certificate.replace(/\.pem$/, '.key')),
    } : undefined,
    proxy: {
      [certificate ? '/api' : '^/api/health$']: {
        target: 'https://localhost:7180',
        changeOrigin: true,
        secure: true,
      },
    },
  },
})

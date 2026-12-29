import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    host: 'localhost',
    port: 5173,
    strictPort: true,
    cors: false,
    proxy: {
      '/api': {
        target: 'https://localhost:7180',
        changeOrigin: true,
        secure: true,
      },
    },
  },
})

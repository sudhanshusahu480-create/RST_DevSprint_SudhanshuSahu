import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  envPrefix: ['VITE_', 'REACT_APP_API_URL', 'REACT_APP_ENV'],
  server: { host: 'localhost', port: 5173, strictPort: true },
  preview: { host: 'localhost' },
  plugins: [react()],
})

import { defineConfig } from 'vite-plus'
import vue from '@vitejs/plugin-vue'

// La API admite este origen tanto en desarrollo como al probar el build local.
const servidorLocal = { port: 5173, strictPort: true }

export default defineConfig({
  plugins: [vue()],
  server: servidorLocal,
  preview: servidorLocal
})

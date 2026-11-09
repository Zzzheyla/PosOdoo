import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [react()],
    server: {
      port: 5173,
      strictPort: true,
      // En desarrollo, /api se reenvía a la API .NET: el navegador habla con un solo origen.
      proxy: { '/api': { target: env.VITE_API_PROXY_TARGET || 'http://localhost:5080', changeOrigin: true } },
    },
    test: { environment: 'node', include: ['src/**/*.test.js'] },
  }
})

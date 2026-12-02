import react, { reactCompilerPreset } from '@vitejs/plugin-react'
import babel from '@rolldown/plugin-babel'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  server: {
    proxy: {
      '/api/auth': 'http://localhost:5101',
      '/api/users': 'http://localhost:5101',
      '/api/games': 'http://localhost:5102',
      '/api/categories': 'http://localhost:5102',
      '/api/demo-matches': 'http://localhost:5102',
      '/api/demo-hub': { target: 'http://localhost:5102', ws: true },
      '/api/cart': 'http://localhost:5103',
      '/api/orders': 'http://localhost:5104',
    },
  },
  plugins: [
    react(),
    ...(process.env.VITEST ? [] : [babel({ presets: [reactCompilerPreset()] })]),
  ],
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
})

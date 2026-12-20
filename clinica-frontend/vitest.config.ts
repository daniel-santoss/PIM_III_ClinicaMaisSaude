import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

// Testes do front (ver docs/adr/0012): lógica pura e componentes com Testing Library, num DOM
// simulado (jsdom). Rode com "npm test".
export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    include: ['src/**/*.test.{ts,tsx}'],
  },
})

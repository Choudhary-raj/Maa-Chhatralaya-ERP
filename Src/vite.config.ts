import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

// The .NET API has no CORS policy, so the browser talks to it same-origin: in dev, /api is
// proxied to the API. Override the target with VITE_API_PROXY_TARGET.
const apiTarget = process.env.VITE_API_PROXY_TARGET ?? 'http://localhost:5282';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    proxy: {
      '/api': { target: apiTarget, changeOrigin: true },
    },
  },
  test: {
    environment: 'jsdom',
    globals: false,
    environmentOptions: { jsdom: { url: 'http://localhost/' } },
    include: ['**/*.test.{ts,tsx}'],
    exclude: ['node_modules/**'],
  },
});

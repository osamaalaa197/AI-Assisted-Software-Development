/// <reference types="vitest/config" />
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// ADR-005 / ADR-014. Production: built into the API's wwwroot and served by the API (task-specs T-03 Q1).
// Development: `npm run dev` proxies /api to the API (`dotnet run`, https://localhost:8443, ADR-011).
export const API_ORIGIN = 'https://localhost:8443';

export default defineConfig({
  plugins: [react()],
  build: {
    outDir: '../src/GeoAssets.Api/wwwroot',
    emptyOutDir: true,
    // The CSP has `font-src 'self'` (ADR-006) and no `data:`. Vite inlines any asset under 4 KB as a data: URL, which
    // included the eight Cyrillic-ext font files (1.1-1.5 KB) of @fontsource/ibm-plex-sans-arabic, so the browser refused
    // them. Fonts are always emitted as files; every other asset keeps the default (undefined = default 4096 rule).
    assetsInlineLimit: (file) => (/\.woff2?$/i.test(file) ? false : undefined),
  },
  server: {
    proxy: {
      // Development only: the API uses the local mkcert certificate, which Node does not read from the OS store.
      // POST /api/auth/login requires Origin = the API's own scheme + host (task-specs T-04 Q2, D-46), so the proxy
      // forwards with the API's Host (changeOrigin) and replaces the browser's dev-server Origin with the API origin.
      '/api': { target: API_ORIGIN, changeOrigin: true, secure: false, headers: { origin: API_ORIGIN } },
    },
  },
  test: {
    environment: 'jsdom',
    include: ['src/test/unit/**/*.test.{ts,tsx}'],
    setupFiles: ['src/test/unit/setup.ts'],
  },
});

import { defineConfig, devices } from '@playwright/test';

// End-to-end tests run against the production build served under a sub-path,
// the same way the app will be hosted. Build first with the same base: `npm run build:lab` serves /lab/pakt/;
// for GitHub Pages, `npx ng build --base-href /Pakt/` and `PAKT_BASE=/Pakt/ npx playwright test`.
const port = 4300;
const base = process.env['PAKT_BASE'] ?? '/lab/pakt/';

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env['CI'],
  retries: process.env['CI'] ? 1 : 0,
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: `http://localhost:${port}${base}`,
    trace: 'off',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 1000 } } },
    { name: 'phone', use: { ...devices['Pixel 7'] } },
  ],
  webServer: {
    command: `node scripts/serve.mjs --port ${port} --base ${base}`,
    url: `http://localhost:${port}${base}`,
    reuseExistingServer: !process.env['CI'],
  },
});

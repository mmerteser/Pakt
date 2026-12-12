// Takes the README screenshots from the real app with Playwright.
// Run after `npm run build:lab`, with `node scripts/serve.mjs --base /lab/pakt/` serving on port 4300.
import { chromium, devices } from '@playwright/test';
import { mkdirSync } from 'node:fs';
import { resolve } from 'node:path';

const url = process.env.PAKT_URL ?? 'http://localhost:4300/lab/pakt/';
const out = resolve(import.meta.dirname, '..', '..', 'docs', 'img');
mkdirSync(out, { recursive: true });

const browser = await chromium.launch();
const shots = [
  { file: 'pakt-desktop-dark.png', options: { viewport: { width: 1440, height: 1320 }, colorScheme: 'dark', deviceScaleFactor: 1.5 } },
  { file: 'pakt-phone-light.png', options: { ...devices['iPhone 13'], colorScheme: 'light' } },
];

for (const shot of shots) {
  const context = await browser.newContext({ ...shot.options, reducedMotion: 'reduce' });
  const page = await context.newPage();
  await page.goto(url);
  await page.getByTestId('total').waitFor();
  await page.getByTestId('scene-canvas').scrollIntoViewIfNeeded();
  await page.evaluate(() => scrollTo(0, 0));
  await page.waitForTimeout(1500);
  await page.screenshot({ path: resolve(out, shot.file) });
  await context.close();
  console.log(`wrote docs/img/${shot.file}`);
}
await browser.close();

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

/** The page with the sample order, after the engine has answered. */
async function openSample(page: Page) {
  await page.goto('./');
  await expect(page.getByTestId('total')).toHaveText(/\d/, { timeout: 30_000 });
}

/** Waits until the last edit is packed and written to the address bar. */
async function settle(page: Page) {
  await page.waitForTimeout(700);
  await expect(page.locator('section[aria-busy="false"]')).toHaveCount(1);
}

/** Errors in the console fail the test: a broken engine load must not go unnoticed. */
test.beforeEach(async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  page.on('console', (m) => {
    if (m.type() === 'error') errors.push(m.text());
  });
  (page as Page & { errors: string[] }).errors = errors;
});

test.afterEach(async ({ page }) => {
  expect((page as Page & { errors: string[] }).errors).toEqual([]);
});

test('opens with a sample order and a recommendation', async ({ page }) => {
  await openSample(page);

  await expect(page.locator('h1')).toHaveCount(1);
  await expect(page.locator('h1')).toHaveText('Pakt');
  await expect(page.getByTestId('recommended')).not.toBeEmpty();
  await expect(page.getByTestId('saving').first()).toContainText('desi/kg');
  await expect(page.getByTestId('alternatives')).toBeVisible();
  await expect(page.getByTestId('scene-canvas')).toBeVisible();
});

test('changing the order changes the result', async ({ page }) => {
  await openSample(page);
  const before = await page.getByTestId('total').textContent();

  const quantity = page.getByRole('textbox', { name: 'Seramik kupa, Adet' });
  await quantity.fill('30');

  await expect(page.getByTestId('total')).not.toHaveText(before!);
});

test('a shared link opens the same order', async ({ page, context }) => {
  await openSample(page);
  await page.getByRole('textbox', { name: 'Ürün 1' }).fill('Çay bardağı');
  await page.getByRole('textbox', { name: 'Çay bardağı, Adet' }).fill('7');

  // Wait for the engine and the address bar to catch up with the last edit, then open it in a fresh tab.
  await settle(page);
  const total = await page.getByTestId('total').textContent();
  const shared = page.url();
  expect(shared).toMatch(/#s=[\w-]+$/);
  const other = await context.newPage();
  await other.goto(shared);

  await expect(other.getByRole('textbox', { name: 'Ürün 1' })).toHaveValue('Çay bardağı');
  await expect(other.getByRole('textbox', { name: 'Çay bardağı, Adet' })).toHaveValue('7');
  await expect(other.getByTestId('total')).toHaveText(total!, { timeout: 30_000 });
});

test('the copy button puts the share link on the clipboard', async ({ page, context, browserName }) => {
  test.skip(browserName !== 'chromium', 'clipboard permissions are Chromium-only here');
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await openSample(page);

  await page.getByTestId('copy-link').click();

  await expect(page.getByText('Bağlantı kopyalandı.')).toBeVisible();
  const copied = await page.evaluate(() => navigator.clipboard.readText());
  expect(copied).toBe(`${new URL('./', page.url()).href}${new URL(copied).hash}`);
  expect(copied).toMatch(/#s=[\w-]+$/);
});

test('products can be pasted from a spreadsheet', async ({ page }) => {
  await openSample(page);

  await page.getByRole('button', { name: /^Excel.den yapıştır$/ }).click();
  await page.getByTestId('paste-text').fill('Ürün\tE\tB\tY\tkg\tadet\nKitap\t24\t17\t3\t0,6\t2\nŞişe\t8\t8\t30\t1,2\t1\tevet');
  await expect(page.getByText('2 ürün eklenecek.')).toBeVisible();
  await page.getByRole('button', { name: 'Siparişin yerine koy' }).click();

  const names = page.getByTestId('items').getByRole('textbox', { name: /^Ürün \d$/ });
  await expect(names).toHaveCount(2);
  await expect(names.nth(0)).toHaveValue('Kitap');
  await expect(page.getByRole('checkbox', { name: 'Bu taraf yukarı' }).nth(1)).toBeChecked();
});

test('a product larger than every box is reported', async ({ page }) => {
  await openSample(page);

  await page.getByRole('textbox', { name: 'Seramik kupa, en (cm)' }).fill('120');

  await expect(page.getByText('Sığmayan ürünler')).toBeVisible();
  await expect(page.getByText('Hiçbir koliye sığmıyor.').first()).toBeVisible();
});

test('the packing plays step by step', async ({ page }) => {
  await openSample(page);
  const slider = page.getByTestId('step');
  const total = Number(await slider.getAttribute('max'));
  expect(total).toBeGreaterThan(0);

  await page.getByRole('button', { name: 'Başa dön' }).click();
  await expect(slider).toHaveValue('0');
  await expect(page.getByText('Koli boş.')).toBeVisible();
  await page.getByTestId('play').click();
  await expect(slider).toHaveValue(String(total), { timeout: total * 600 + 2000 });
});

test('the theme switches, persists and has no flash', async ({ page }) => {
  await openSample(page);
  const html = page.locator('html');
  const start = await html.getAttribute('data-theme');
  const other = start === 'dark' ? 'light' : 'dark';

  await page.getByTestId('theme').click();
  await expect(html).toHaveAttribute('data-theme', other);
  const background = await page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  expect(background).toBe(other === 'dark' ? 'rgb(11, 15, 14)' : 'rgb(248, 250, 249)');

  await page.reload();
  // Set by the inline script in index.html, before Angular starts.
  await expect(html).toHaveAttribute('data-theme', other);
});

test('first visit follows the system theme', async ({ browser }) => {
  for (const scheme of ['light', 'dark'] as const) {
    const context = await browser.newContext({ colorScheme: scheme });
    const page = await context.newPage();
    await page.goto('./');
    await expect(page.locator('html')).toHaveAttribute('data-theme', scheme);
    await context.close();
  }
});

test('works with the keyboard alone', async ({ page, isMobile }) => {
  test.skip(isMobile, 'keyboard flow is a desktop concern');
  await openSample(page);

  // The skip link is the first stop and jumps to the order.
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Siparişe geç' })).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByTestId('theme')).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('html')).toHaveAttribute('data-theme', /light|dark/);

  // Add a product and fill it in without the mouse.
  await page.getByRole('button', { name: 'Ürün ekle' }).focus();
  await page.keyboard.press('Enter');
  const name = page.getByRole('textbox', { name: 'Ürün 5' });
  await expect(name).toBeFocused();
  await page.keyboard.type('Vazo');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('textbox', { name: 'Vazo, en (cm)' })).toBeFocused();
  await page.keyboard.type('5');

  // The usual box is a radio group; arrows move the choice.
  await page.getByRole('radio', { name: 'Genelde bunu kullanırım' }).nth(3).focus();
  await page.keyboard.press('ArrowDown');
  await expect(page.getByRole('radio', { name: 'Genelde bunu kullanırım' }).nth(4)).toBeChecked();

  // The 3D view turns with the arrow keys.
  const canvas = page.getByTestId('scene-canvas');
  await canvas.focus();
  await expect(canvas).toBeFocused();
  await page.keyboard.press('ArrowLeft');

  // Focus is always visible.
  const outline = await page.evaluate(() => getComputedStyle(document.activeElement!).outlineStyle);
  expect(outline).not.toBe('none');
});

test('fits a phone screen without sideways scrolling', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await openSample(page);

  const widths = await page.evaluate(() => [document.documentElement.scrollWidth, innerWidth]);
  expect(widths[0]).toBeLessThanOrEqual(widths[1]);
  await expect(page.getByTestId('total')).toBeInViewport();

  // No card hides content behind a sideways scroll either: every table fits its card.
  const wraps = page.locator('.table-wrap');
  await expect(wraps).toHaveCount(2);
  for (const wrap of await wraps.all()) {
    const [scroll, client] = await wrap.evaluate((el) => [el.scrollWidth, el.clientWidth]);
    expect(scroll).toBeLessThanOrEqual(client);
  }
  const panels = page.locator('.panel');
  for (const panel of await panels.all()) {
    const overflow = await panel.evaluate((el) => {
      const box = el.getBoundingClientRect();
      return [...el.querySelectorAll('*')].some((child) => child.getBoundingClientRect().right > box.right + 1);
    });
    expect(overflow).toBe(false);
  }
});

for (const scheme of ['dark', 'light'] as const) {
  test(`has no WCAG A/AA violations in the ${scheme} theme`, async ({ browser, isMobile }) => {
    test.skip(isMobile, 'checked once, at desktop size');
    const context = await browser.newContext({ colorScheme: scheme, viewport: { width: 1440, height: 1000 } });
    const page = await context.newPage();
    await openSample(page);
    await page.getByRole('button', { name: /^Excel.den yapıştır$/ }).click();

    const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();

    expect(results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
    await context.close();
  });
}

// Number fields must show four digits uncut at every width, including the two-column layout
// where the input panel is narrow and a side panel of about 720 px.
for (const width of [720, 900, 1040, 1200, 1300]) {
  test(`number fields show four digits at ${width} px`, async ({ page, isMobile }) => {
    test.skip(isMobile, 'desktop widths');
    await page.setViewportSize({ width, height: 900 });
    await openSample(page);
    await expect(page.locator('app-num input').first()).toBeVisible();

    const clipped = await page.locator('app-num input').evaluateAll((inputs) =>
      (inputs as HTMLInputElement[])
        .map((input) => {
          // Measure with a four-digit value without firing input events, then put the value back.
          const value = input.value;
          input.value = '8888';
          const cut = input.scrollWidth > input.clientWidth;
          input.value = value;
          return cut ? input.getAttribute('aria-label') : null;
        })
        .filter((label) => label !== null),
    );

    expect(clipped).toEqual([]);
  });
}

import { appendFileSync } from 'node:fs';
import { performance } from 'node:perf_hooks';
import { expect, test } from '@playwright/test';
import { text, useLang } from './support';

const query = 'Demo asset 09999';
const status = 'NEEDS_MAINTENANCE';
const limitMs = 2000;

test('TC060_search_with_category_and_status_returns_seeded_asset_within_2s', async ({ page }) => {
  await useLang(page, 'en');

  const categoriesResponse = await page.request.get('/api/categories');
  expect(categoriesResponse.status()).toBe(200);
  const categories = await categoriesResponse.json() as { id: number; nameEn: string }[];
  const category = categories.find((item) => item.nameEn === 'Signboards');
  if (!category) throw new Error('T-13 demo category Signboards was not present.');

  await page.goto(`/assets?categoryIds=${category.id}&statuses=${status}`);
  const resultCount = page.locator('.count');
  await expect(resultCount).toBeVisible();
  const initialCount = await resultCount.textContent();
  expect(initialCount).not.toBe('1 result');

  const search = page.getByRole('searchbox', { name: text('en', 'search') });
  const startedAt = await page.evaluate(() => performance.now());
  await search.fill(query);
  await expect(page).toHaveURL(/q=Demo(\+|%20)asset(\+|%20)09999/);
  await expect(resultCount).toHaveText('1 result');
  await expect(page.getByRole('row').filter({ hasText: query })).toHaveCount(1);
  const uiMs = await page.evaluate((start) => performance.now() - start, startedAt);

  const params = new URLSearchParams({
    q: query,
    categoryIds: String(category.id),
    statuses: status,
  });
  const apiStartedAt = performance.now();
  const apiResponse = await page.request.get(`/api/assets?${params.toString()}`);
  expect(apiResponse.status()).toBe(200);
  const payload = await apiResponse.json() as { total: number; items: { name: string; status: string }[] };
  const apiMs = performance.now() - apiStartedAt;
  expect(payload.total).toBe(1);
  expect(payload.items[0]).toMatchObject({ name: query, status });

  const measurement = {
    tc: 'TC-060',
    query,
    category: category.nameEn,
    status,
    uiMs: Number(uiMs.toFixed(2)),
    apiMs: Number(apiMs.toFixed(2)),
    limitMs,
  };
  console.log(`T15_PERFORMANCE ${JSON.stringify(measurement)}`);
  if (process.env.T15_PERFORMANCE_OUTPUT) {
    appendFileSync(process.env.T15_PERFORMANCE_OUTPUT, `${JSON.stringify(measurement)}\n`);
  }

  expect(uiMs, 'search/filter results rendered within the NFR-04 limit').toBeLessThanOrEqual(limitMs);
  expect(apiMs, 'search/filter API response within the NFR-04 limit').toBeLessThanOrEqual(limitMs);
});

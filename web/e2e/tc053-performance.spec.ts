import { appendFileSync } from 'node:fs';
import { expect, test, type Locator } from '@playwright/test';
import { useLang } from './support';

const activeAssets = 10_000;
const limitMs = 3000;
const panDelta = { x: 96, y: 64 };

async function visibleMarkerBoxes(map: Locator) {
  return map.evaluate((element) => {
    const mapBounds = element.getBoundingClientRect();
    return Array.from(element.querySelectorAll<HTMLElement>('.leaflet-marker-icon'))
      .map((icon) => {
        const { x, y, width, height } = icon.getBoundingClientRect();
        return { x, y, width, height };
      })
      .filter((box) =>
        box.width > 0 && box.height > 0
        && box.x < mapBounds.right && box.x + box.width > mapBounds.left
        && box.y < mapBounds.bottom && box.y + box.height > mapBounds.top);
  });
}

test('TC053_map_with_10000_active_assets_is_usable_within_3s', async ({ page }) => {
  await useLang(page, 'en');
  await page.goto('/map');

  const map = page.locator('.assets-map');
  await expect(map).toHaveAttribute('data-ready', 'true', { timeout: 15_000 });
  await expect(page.locator('.count')).toHaveText('10,000 results', { timeout: 15_000 });

  const before = await visibleMarkerBoxes(map);
  if (before.length === 0) throw new Error('The map had no visible marker or cluster to measure.');

  const dragStart = await map.evaluate((element) => {
    const bounds = element.getBoundingClientRect();
    const icons = Array.from(element.querySelectorAll<HTMLElement>('.leaflet-marker-icon'));
    const controls = Array.from(element.querySelectorAll<HTMLElement>('.leaflet-control'));
    for (let y = bounds.top + 60; y <= bounds.bottom - 120; y += 40) {
      for (let x = bounds.left + 40; x <= bounds.right - 140; x += 40) {
        const covered = [...icons, ...controls].some((item) => {
          const box = item.getBoundingClientRect();
          return x >= box.left && x <= box.right && y >= box.top && y <= box.bottom;
        });
        if (!covered) return { x, y };
      }
    }
    return null;
  });
  if (!dragStart) throw new Error('Could not find an unobstructed map surface for the pan measurement.');

  const panStartedAt = await page.evaluate(() => performance.now());
  await page.mouse.move(dragStart.x, dragStart.y);
  await page.mouse.down();
  await page.mouse.move(dragStart.x + panDelta.x, dragStart.y + panDelta.y, { steps: 8 });
  await page.mouse.up();

  await expect.poll(async () => {
    const after = await visibleMarkerBoxes(map);
    return after.some((box, index) => {
      const previous = before[index];
      return previous !== undefined && (box.x !== previous.x || box.y !== previous.y);
    });
  }, { timeout: 10_000, message: 'A pan did not move a visible marker or cluster.' }).toBe(true);
  await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => resolve())));

  const measurement = await page.evaluate((panStart) => {
    const navigation = performance.getEntriesByType('navigation')[0];
    if (!navigation) throw new Error('Navigation timing was not available.');
    return {
      navigationToUsableMs: Number((performance.now() - navigation.startTime).toFixed(2)),
      panRenderMs: Number((performance.now() - panStart).toFixed(2)),
    };
  }, panStartedAt);
  const result = {
    tc: 'TC-053',
    activeAssets,
    viewport: '1366x768',
    ...measurement,
    limitMs,
    panCompletion: 'visible marker/cluster bounding box changed; animation frame completed',
  };
  console.log(`T15_PERFORMANCE ${JSON.stringify(result)}`);
  if (process.env.T15_PERFORMANCE_OUTPUT) {
    appendFileSync(process.env.T15_PERFORMANCE_OUTPUT, `${JSON.stringify(result)}\n`);
  }

  expect(result.navigationToUsableMs, 'map data and pan render completed within the NFR-04 page limit')
    .toBeLessThanOrEqual(limitMs);
});

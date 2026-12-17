// TC-005 (E part; the API part is T-04): without a session, protected pages ask for sign-in and bring the user back
// afterwards (same-origin relative return URL only); sign-out ends the session on the server — the old cookie,
// replayed, gets 401 — and protected pages need sign-in again.
import { expect, test, type Page } from '@playwright/test';
import { ADMIN, SIGNED_OUT, text } from './support';

test.use({ storageState: SIGNED_OUT });

async function signIn(page: Page) {
  await page.getByLabel(text('ar', 'username')).fill(ADMIN.username);
  await page.getByLabel(text('ar', 'password')).fill(ADMIN.password);
  await page.getByRole('button', { name: text('ar', 'signin'), exact: true }).click();
}

test('TC005_sign_in_returns_to_the_page_asked_for_and_sign_out_ends_the_session', async ({ page, context }) => {
  await page.goto('/assets?q=lamp');
  await expect(page).toHaveURL(/\/login\?returnUrl=%2Fassets%3Fq%3Dlamp$/);
  await signIn(page);
  await expect(page).toHaveURL(/\/assets\?q=lamp$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'assets'));

  const signedIn = await context.cookies();
  await page.getByRole('button', { name: text('ar', 'signout') }).click();
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'signin'));

  await page.goto('/categories');
  await expect(page).toHaveURL(/\/login\?returnUrl=%2Fcategories$/);
  expect((await page.request.get('/api/auth/me')).status()).toBe(401);

  await context.addCookies(signedIn); // replay the cookie from before sign-out: revoked on the server
  expect((await page.request.get('/api/auth/me')).status()).toBe(401);
});

test('TC005_a_return_url_to_another_site_lands_on_the_dashboard', async ({ page, baseURL }) => {
  await page.goto(`/login?returnUrl=${encodeURIComponent('https://evil.example/')}`);
  await signIn(page);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(text('ar', 'dashboard'));
  expect(page.url()).toBe(`${new URL(baseURL!).origin}/`); // stayed on the app
});

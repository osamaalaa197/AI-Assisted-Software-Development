// Signs in once per run as the E2E admin (the first admin of the run's .env, FR-03) and saves the session for the
// Chromium and WebKit projects (T-05 Q2): sign-in is limited to 20 requests per client per minute (ADR-007), so
// tests reuse this session; only the sign-in and sign-out tests (TC-001, TC-005) sign in themselves.
import { expect, test as setup } from '@playwright/test';
import { ADMIN, ADMIN_STATE, signInByApi } from './support';

setup('sign in as the E2E admin', async ({ request }) => {
  await signInByApi(request, ADMIN.username, ADMIN.password);
  expect((await request.get('/api/auth/me')).status()).toBe(200);
  await request.storageState({ path: ADMIN_STATE });
});

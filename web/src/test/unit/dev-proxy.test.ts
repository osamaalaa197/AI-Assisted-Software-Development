// Development proxy vs the sign-in Origin check (task-specs T-04 Q2, D-46): POST /api/auth/login answers 403 unless
// Origin equals the API's own scheme + host, so `npm run dev` must forward with the API's Host and Origin.
import { describe, expect, it } from 'vitest';
import config, { API_ORIGIN } from '../../../vite.config';

describe('vite dev proxy', () => {
  it('TC010_dev_proxy_sends_the_api_origin_so_sign_in_passes_the_origin_check', () => {
    const proxy = config.server?.proxy?.['/api'];

    expect(API_ORIGIN).toBe('https://localhost:8443');
    expect(proxy).toMatchObject({ target: API_ORIGIN, changeOrigin: true, headers: { origin: API_ORIGIN } });
  });
});

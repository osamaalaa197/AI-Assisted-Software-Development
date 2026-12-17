// TC-065 (shared rule: every task that renders user text adds its surface): the header shows the signed-in
// user's full name as text, never as HTML.
import { screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { renderRoute } from './render';

const payloads = ['<img src=x onerror="window.__xss=1">', '<script>window.__xss=1</script>'];

vi.mock('../../features/auth/hooks/useSession', () => ({
  useSession: () => ({ fullName: (globalThis as { __name?: string }).__name ?? '', username: 'x', role: 'ADMIN' }),
}));

describe('TC-065 header user text', () => {
  it.each(payloads)('TC065_header_full_name_is_text_not_html %#', async (payload) => {
    (globalThis as { __name?: string }).__name = payload;
    renderRoute('/', 'en');
    const name = await screen.findByText(payload);
    expect(name.tagName).toBe('BDI');
    expect(document.querySelector('header img, header script')).toBeNull();
    expect((window as { __xss?: number }).__xss).toBeUndefined();
  });
});

// TC-065 (shared rule: every task that renders user text adds its surface): the header shows the signed-in
// user's full name as text, never as HTML; SCR-09 shows category names (table, row button names, delete dialog)
// as text (T-06).
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import en from '../../shared/lib/i18n/en.json';
import { json, renderRoute } from './render';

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

describe('TC-065 category names (SCR-09)', () => {
  it.each(payloads)('TC065_category_names_are_text_not_html %#', async (payload) => {
    (globalThis as { __name?: string }).__name = 'Admin';
    const user = userEvent.setup();
    const rows = [{ id: 7, nameAr: payload, nameEn: payload, assetCount: 0 }];
    renderRoute('/categories', 'en', { api: (path) => (path === '/api/categories' ? json(200, rows) : undefined) });
    const cells = await screen.findAllByText(payload);
    expect(cells.map((c) => c.tagName)).toEqual(['BDI', 'BDI']);
    await user.click(screen.getByRole('button', { name: `${en.del}: ${payload}` }));
    expect(within(screen.getByRole('dialog')).getByText(payload).tagName).toBe('BDI');
    expect(document.querySelector('main img, main script, dialog img, dialog script')).toBeNull();
    expect((window as { __xss?: number }).__xss).toBeUndefined();
  });
});

// T-07: the users table (full name and username) and the set-password dialog title show user text as text.
describe('TC-065 users screen user text', () => {
  it.each(payloads)('TC065_users_table_and_dialog_title_show_names_as_text_not_html %#', async (payload) => {
    const user = userEvent.setup();
    const evil = { id: 7, fullName: payload, username: payload, role: 'VIEWER', isActive: true, createdAt: '2026-12-01T08:00:00Z' };
    renderRoute('/users', 'en', {
      api: (path) => (path === '/api/users' ? new Response(JSON.stringify([evil]), { status: 200, headers: { 'Content-Type': 'application/json' } }) : undefined),
    });

    await screen.findByRole('button', { name: `Password: ${payload}` });
    const cells = within(screen.getByRole('main')).getAllByText(payload);
    expect(cells.map((c) => c.tagName)).toEqual(['BDI', 'BDI']);
    await user.click(screen.getByRole('button', { name: `Password: ${payload}` }));
    expect(screen.getByRole('dialog')).toHaveAccessibleName(`Password: ${payload}`);
    expect(document.querySelector('main img, main script, dialog img, dialog script')).toBeNull();
    expect((window as { __xss?: number }).__xss).toBeUndefined();
  });
});

// T-10 (shared rule): the proximity panel lists the neighbour's name as text, never as HTML (ui-spec §4, §6).
describe('TC-065 proximity panel (SCR-08)', () => {
  it.each(payloads)('TC065_proximity_names_are_text_not_html %#', async (payload) => {
    (globalThis as { __name?: string }).__name = 'Admin';
    const subject = {
      id: 7, assetNumber: 'AST-000007', name: 'Lamp 7', category: { id: 1, nameAr: 'أعمدة', nameEn: 'Street lights' }, status: 'GOOD',
      lat: 24.5, lng: 46.5, notes: null, registeredAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', hasPhoto: false, version: 1,
    };
    renderRoute('/assets/7/edit', 'en', {
      api: (path) => {
        if (path === '/api/assets/7') return json(200, subject);
        if (path === '/api/categories') return json(200, [{ id: 1, nameAr: 'أعمدة', nameEn: 'Street lights', assetCount: 0 }]);
        if (path === '/api/config') return json(200, { tileUrl: 'https://tiles.example/{z}/{x}/{y}.png' });
        if (path.startsWith('/api/assets/nearby')) {
          const nearby = path.includes('categoryId=')
            ? [{ id: 9, assetNumber: 'AST-000009', name: payload, lat: 24.50003, lng: 46.50002, distanceM: 4.2 }]
            : [];
          return json(200, { insideKsa: true, nearby });
        }
        return undefined;
      },
    });
    const name = await screen.findByText(payload);
    expect(name.tagName).toBe('BDI');
    expect(document.querySelector('.prox img, .prox script')).toBeNull();
    expect((window as { __xss?: number }).__xss).toBeUndefined();
  });
});

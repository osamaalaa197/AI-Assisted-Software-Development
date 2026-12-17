// SCR-10 / SCR-11 (T-07 part 2) on the real routes with a fake API: TC-011 (create from the dialog; 7-character
// password refused in the browser), TC-012/TC-077 (server codes under the username field), TC-016 (own row: role and
// deactivate disabled), TC-017 (LAST_ACTIVE_ADMIN shown), RV-AR-27 (row buttons named with the user's name).
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import type { User } from '../../features/users/api/users';
import { json, noContent, PROTOTYPE_ADMIN, renderRoute } from './render';

const NOURA: User = { id: 2, fullName: 'نورة القحطاني', username: 'noura', role: 'VIEWER', isActive: true, createdAt: '2026-12-01T08:00:00Z' };
const OMAR: User = { id: 3, fullName: 'Omar Saleh', username: 'omar', role: 'VIEWER', isActive: false, createdAt: '2026-12-02T08:00:00Z' };
const ME: User = { ...PROTOTYPE_ADMIN, role: 'ADMIN', isActive: true, createdAt: '2026-11-30T08:00:00Z' };

const fieldErrors = (errors: Record<string, string[]>) =>
  new Response(JSON.stringify({ status: 400, errors }), { status: 400, headers: { 'Content-Type': 'application/problem+json' } });
const problemOf = (status: number, code: string) =>
  new Response(JSON.stringify({ status, code }), { status, headers: { 'Content-Type': 'application/problem+json' } });

function renderUsers(api: (path: string, init: RequestInit) => Response | undefined = () => undefined, lang: 'ar' | 'en' = 'en') {
  return renderRoute('/users', lang, {
    api: (path, init) => api(path, init) ?? (path === '/api/users' && (init.method ?? 'GET') === 'GET' ? json(200, [ME, NOURA, OMAR]) : undefined),
  });
}

describe('SCR-10 users list', () => {
  it('TC013_list_shows_every_user_with_role_and_status_and_marks_your_own_row', async () => {
    renderUsers();
    const row = (await screen.findByText('Omar Saleh')).closest('tr')!;
    expect(within(row).getByText('Viewer')).toBeInTheDocument();
    expect(within(row).getByText('Deactivated')).toBeInTheDocument();
    const own = within(screen.getByRole('main')).getByText(PROTOTYPE_ADMIN.fullName).closest('tr')!;
    expect(within(own).getByText('(You)')).toBeInTheDocument();
  });

  it('TC016_own_row_deactivate_is_disabled_with_the_reason', async () => {
    renderUsers();
    const own = await screen.findByRole('button', { name: `Deactivate: ${PROTOTYPE_ADMIN.fullName}` });
    expect(own).toBeDisabled();
    expect(own).toHaveAttribute('title', "You can't change your own role or deactivate yourself");
    expect(screen.getByRole('button', { name: `Deactivate: ${NOURA.fullName}` })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Reactivate: Omar Saleh' })).toBeEnabled();
  });

  it('TC016_own_row_edit_dialog_has_the_role_disabled_with_the_reason', async () => {
    const user = userEvent.setup();
    renderUsers();
    await user.click(await screen.findByRole('button', { name: `Edit: ${PROTOTYPE_ADMIN.fullName}` }));
    const role = within(screen.getByRole('dialog', { name: 'Edit user' })).getByRole('combobox', { name: /Role/ });
    expect(role).toBeDisabled();
    expect(role).toHaveAccessibleDescription("You can't change your own role or deactivate yourself");
  });

  it('TC011_row_buttons_carry_the_users_name_in_their_accessible_name_RV_AR_27', async () => {
    renderUsers();
    expect(await screen.findByRole('button', { name: `Edit: ${NOURA.fullName}` })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: `Password: ${NOURA.fullName}` })).toBeInTheDocument();
  });
});

describe('SCR-11 add user', () => {
  it('TC011_add_user_sends_the_trimmed_fields_and_closes_the_dialog', async () => {
    const user = userEvent.setup();
    const { calls } = renderUsers((path, init) =>
      path === '/api/users' && init.method === 'POST' ? json(201, { ...NOURA, id: 9 }) : undefined);
    await user.click(await screen.findByRole('button', { name: 'Add user' }));
    const dialog = screen.getByRole('dialog', { name: 'Add user' });

    await user.type(within(dialog).getByLabelText(/Full name/), '  Sara Ali ');
    await user.type(within(dialog).getByLabelText(/Username/), 'sara.a');
    await user.selectOptions(within(dialog).getByRole('combobox', { name: /Role/ }), 'ADMIN');
    await user.type(within(dialog).getByLabelText(/^Password/), '12345678{Enter}');

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    const post = calls.find((c) => c.method === 'POST' && c.path === '/api/users');
    expect(post?.body).toEqual({ fullName: 'Sara Ali', username: 'sara.a', role: 'ADMIN', password: '12345678' });
  });

  it('TC011_password_of_7_characters_is_refused_in_the_browser_and_nothing_is_sent', async () => {
    const user = userEvent.setup();
    const { calls } = renderUsers();
    await user.click(await screen.findByRole('button', { name: 'Add user' }));
    const dialog = screen.getByRole('dialog', { name: 'Add user' });
    await user.type(within(dialog).getByLabelText(/Full name/), 'Sara');
    await user.type(within(dialog).getByLabelText(/Username/), 'sara');
    await user.type(within(dialog).getByLabelText(/^Password/), '1234567{Enter}');

    const password = within(dialog).getByLabelText(/^Password/);
    expect(password).toHaveAttribute('aria-invalid', 'true');
    expect(password).toHaveFocus();
    expect(calls.some((c) => c.method === 'POST' && c.path === '/api/users')).toBe(false);
  });

  it('TC012_username_taken_is_shown_under_the_username_field', async () => {
    const user = userEvent.setup();
    renderUsers((path, init) => (path === '/api/users' && init.method === 'POST' ? problemOf(409, 'USERNAME_TAKEN') : undefined));
    await user.click(await screen.findByRole('button', { name: 'Add user' }));
    const dialog = screen.getByRole('dialog', { name: 'Add user' });
    await user.type(within(dialog).getByLabelText(/Full name/), 'Sara');
    await user.type(within(dialog).getByLabelText(/Username/), 'NOURA');
    await user.type(within(dialog).getByLabelText(/^Password/), '12345678{Enter}');

    const username = within(dialog).getByLabelText(/Username/);
    await waitFor(() => expect(username).toHaveAccessibleDescription('Username already in use'));
    expect(username).toHaveFocus();
  });

  it('TC077_username_format_error_uses_the_ui_spec_username_format_text_in_both_languages', async () => {
    for (const [lang, text] of [['en', 'Username may contain letters, digits and . _ - only, without spaces'],
      ['ar', 'اسم المستخدم يقبل الحروف والأرقام و . _ - فقط، بدون مسافات']] as const) {
      const user = userEvent.setup();
      const view = renderUsers((path, init) =>
        path === '/api/users' && init.method === 'POST' ? fieldErrors({ username: ['INVALID_VALUE'] }) : undefined, lang);
      await user.click(await screen.findByRole('button', { name: lang === 'en' ? 'Add user' : 'إضافة مستخدم' }));
      const dialog = screen.getByRole('dialog');
      const [name, username, password] = within(dialog).getAllByRole('textbox').concat(
        [dialog.querySelector<HTMLInputElement>('input[type=password]')!]);
      await user.type(name!, 'Sara');
      await user.type(username!, 'with space');
      await user.type(password!, '12345678{Enter}');
      await waitFor(() => expect(username).toHaveAccessibleDescription(text));
      view.unmount();
    }
  });
});

describe('SCR-10 row actions', () => {
  it('TC017_last_active_admin_on_edit_is_shown_under_role', async () => {
    const user = userEvent.setup();
    const sara: User = { ...NOURA, id: 4, fullName: 'سارة الدوسري', username: 'sara.d', role: 'ADMIN' };
    renderRoute('/users', 'en', {
      api: (path, init) => {
        if (path === '/api/users' && (init.method ?? 'GET') === 'GET') return json(200, [ME, sara]);
        if (path === '/api/users/4' && init.method === 'PUT') return problemOf(422, 'LAST_ACTIVE_ADMIN');
        return undefined;
      },
    });
    await user.click(await screen.findByRole('button', { name: `Edit: ${sara.fullName}` }));
    const dialog = screen.getByRole('dialog', { name: 'Edit user' });
    await user.selectOptions(within(dialog).getByRole('combobox', { name: /Role/ }), 'VIEWER');
    await user.click(within(dialog).getByRole('button', { name: 'Save' }));

    await waitFor(() => expect(within(dialog).getByRole('combobox', { name: /Role/ }))
      .toHaveAccessibleDescription('At least one active admin is required'));
  });

  it('TC014_deactivate_calls_the_api_and_an_error_is_an_error_toast', async () => {
    const user = userEvent.setup();
    const { calls } = renderUsers((path) => (path === '/api/users/2/deactivate' ? problemOf(422, 'LAST_ACTIVE_ADMIN') : path === '/api/users/3/activate' ? noContent() : undefined));

    await user.click(await screen.findByRole('button', { name: 'Reactivate: Omar Saleh' }));
    await user.click(screen.getByRole('button', { name: `Deactivate: ${NOURA.fullName}` }));

    expect(calls.some((c) => c.method === 'POST' && c.path === '/api/users/3/activate')).toBe(true);
    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('At least one active admin is required'));
  });

  it('TC015_set_password_sends_it_and_shows_password_updated', async () => {
    const user = userEvent.setup();
    const { calls } = renderUsers((path, init) => (path === '/api/users/2/password' && init.method === 'PUT' ? noContent() : undefined));
    await user.click(await screen.findByRole('button', { name: `Password: ${NOURA.fullName}` }));
    const dialog = screen.getByRole('dialog');
    expect(dialog).toHaveAccessibleName(`Password: ${NOURA.fullName}`);

    await user.type(within(dialog).getByLabelText(/New password/), 'new-pass-1{Enter}');

    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Password updated'));
    expect(calls.find((c) => c.path === '/api/users/2/password')?.body).toEqual({ password: 'new-pass-1' });
  });
});

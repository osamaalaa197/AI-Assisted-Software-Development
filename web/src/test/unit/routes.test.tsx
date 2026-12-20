// T-03 part 1 check: every route of task-specs T-03 renders its screen (empty state) in the right frame.
// Part of TC-081 (shell screens): the screens the visual harness captures.
import { screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type ar from '../../shared/lib/i18n/ar.json';
import { renderRoute } from './render';

type Key = Exclude<keyof typeof ar, 'errors'>;

const shellRoutes: [path: string, headingKey: Key, titleKey: Key][] = [
  ['/', 'dashboard', 'dashboard'],
  ['/map', 'map', 'map'],
  ['/assets', 'assets', 'assets'],
  ['/assets/new', 'newAsset', 'newAsset'],
  ['/assets/12/edit', 'editAsset', 'editAsset'],
  // '/assets/:id' is the T-11 details page, covered by tc034-tc049-details.test.tsx
  ['/categories', 'categories', 'categories'],
  ['/users', 'users', 'users'],
];

describe('T-03 routes', () => {
  it.each(shellRoutes)('TC081_route_%s_renders_its_screen_inside_the_shell', async (path, headingKey, titleKey) => {
    const { i18n } = renderRoute(path);
    expect(await screen.findByRole('heading', { level: 1, name: i18n.t(headingKey) })).toBeInTheDocument();
    expect(screen.getByRole('banner')).toBeInTheDocument();
    expect(document.title).toBe(`${i18n.t(titleKey)} · ${i18n.t('app')}`);
  });

  it('TC081_route_login_renders_sign_in_without_the_shell', async () => {
    const { i18n } = renderRoute('/login');
    expect(await screen.findByRole('heading', { level: 1, name: i18n.t('signin') })).toBeInTheDocument();
    expect(screen.queryByRole('banner')).toBeNull();
  });

  it('TC081_route_403_renders_the_forbidden_state_with_a_way_home', async () => {
    const { i18n } = renderRoute('/403');
    expect(await screen.findByText(i18n.t('forbidden'))).toBeInTheDocument();
    expect(screen.getByRole('link', { name: i18n.t('home') })).toHaveAttribute('href', '/');
  });

  it('TC081_route_unknown_path_renders_404_with_a_way_home', async () => {
    const { i18n } = renderRoute('/no/such/page');
    expect(await screen.findByText('404')).toBeInTheDocument();
    expect(screen.getByText(i18n.t('notFound'))).toBeInTheDocument();
    expect(screen.getByRole('link', { name: i18n.t('home') })).toHaveAttribute('href', '/');
  });

  it('TC081_shell_marks_the_active_section_with_aria_current', async () => {
    const { i18n } = renderRoute('/map');
    await screen.findByRole('heading', { level: 1 });
    const nav = screen.getAllByRole('navigation', { name: i18n.t('mainNav') })[0]!;
    const current = nav.querySelector('[aria-current="page"]');
    expect(current).toHaveTextContent(i18n.t('assets'));
  });
});

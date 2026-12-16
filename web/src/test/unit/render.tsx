// Renders the real routes in memory, with the real i18n resources.
import { render } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { App, createQueryClient } from '../../app/App';
import { routes } from '../../app/routes';
import { initI18n, type Lang } from '../../shared/lib/i18n';

export function renderRoute(path: string, lang: Lang = 'ar') {
  const i18n = initI18n(lang);
  void i18n.changeLanguage(lang);
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  return { i18n, router, ...render(<App router={router} queryClient={createQueryClient()} />) };
}

import '@fontsource/ibm-plex-sans-arabic/400.css';
import '@fontsource/ibm-plex-sans-arabic/500.css';
import '@fontsource/ibm-plex-sans-arabic/600.css';
import '@fontsource/ibm-plex-sans-arabic/700.css';
import './shared/tokens/tokens.css';
import './app/base.css';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { createBrowserRouter } from 'react-router';
import { App, createQueryClient } from './app/App';
import { routes } from './app/routes';
import { initI18n } from './shared/lib/i18n';

initI18n();
const router = createBrowserRouter(routes);
createRoot(document.getElementById('app')!).render(
  <StrictMode>
    <App router={router} queryClient={createQueryClient(router)} />
  </StrictMode>,
);

// Page frame for every screen: one <h1> and the browser tab title "<screen> · <app>" (RV-AR-14, ui-spec §13).
import { useEffect, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import './page.css';

export function Page({ title, heading = title, children }: { title: string; heading?: string; children?: ReactNode }) {
  const { t } = useTranslation();
  const app = t('app');
  useEffect(() => {
    document.title = `${title} · ${app}`;
  }, [title, app]);
  return (
    <>
      <div className="page-head">
        <h1 tabIndex={-1}>{heading}</h1>
      </div>
      {children}
    </>
  );
}

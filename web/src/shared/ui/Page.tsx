// Page frame for every screen: one <h1> and the browser tab title "<screen> · <app>" (RV-AR-14, ui-spec §13);
// `actions` sit beside the heading, as the prototype's `.page-head` buttons (e.g. «Add user», T-07 Q2).
import { useEffect, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import './page.css';

export function Page({ title, heading = title, actions, children }: {
  title: string;
  heading?: string;
  actions?: ReactNode;
  children?: ReactNode;
}) {
  const { t } = useTranslation();
  const app = t('app');
  useEffect(() => {
    document.title = `${title} · ${app}`;
  }, [title, app]);
  return (
    <>
      <div className="page-head">
        <h1 tabIndex={-1}>{heading}</h1>
        {actions}
      </div>
      {children}
    </>
  );
}

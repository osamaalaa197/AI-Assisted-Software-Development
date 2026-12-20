// SCR-02 Dashboard, converted from the G2 prototype (v1.4.4) `scrDashboard` baseline (task-specs T-14, D-58):
// total with a stacked status bar, the three status rows, and the category bars sorted by the server (count desc,
// id asc). Counts only: no drill-down (OE-03 is future). Loading = skeleton blocks; failure = "Couldn't load
// indicators" with Retry; zero assets = zeros, "No assets yet" and, for an Admin, "Add asset". The "Updated hh:mm"
// time is the browser's clock when the response arrived, in Riyadh time (ui-spec §7); Refresh data re-fetches.
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { categoryName, formatNumber, formatTime } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { Icon } from '../../../shared/ui/Icon';
import { Page } from '../../../shared/ui/Page';
import { DASHBOARD_KEY, fetchDashboard, fetchRole, ROLE_KEY, type Dashboard } from '../api/dashboard';
import './dashboard.css';

/** The three statuses in the order of the prototype: API name → message key and colour/shape class (ui-spec §4). */
const STATUSES = [
  { api: 'GOOD', key: 'GOOD', css: 'GOOD' },
  { api: 'NEEDS_MAINTENANCE', key: 'MAINT', css: 'MAINT' },
  { api: 'OUT_OF_SERVICE', key: 'OUT', css: 'OUT' },
] as const;

export function DashboardPage() {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const dashboard = useQuery({ queryKey: DASHBOARD_KEY, queryFn: fetchDashboard });
  const me = useQuery({ queryKey: ROLE_KEY, queryFn: fetchRole });
  const isAdmin = me.data?.role === 'ADMIN';
  const refresh = () => void dashboard.refetch();

  const actions = (
    <div className="dash-actions">
      {dashboard.dataUpdatedAt ? (
        <span className="updated">
          {t('updated')} <time dateTime={new Date(dashboard.dataUpdatedAt).toISOString()} className="num-t">
            {formatTime(new Date(dashboard.dataUpdatedAt), lang)}
          </time>
        </span>
      ) : null}
      <button type="button" className="btn" onClick={refresh} disabled={dashboard.isFetching}>
        <Icon name="refresh" />
        {t('refresh')}
      </button>
    </div>
  );

  return (
    <Page title={t('dashboard')} actions={actions}>
      {dashboard.isError ? (
        <div className="panel empty" role="alert">
          <Icon name="alert" />
          <strong>{t('dashLoadError')}</strong>
          <button type="button" className="btn" onClick={refresh}>
            <Icon name="refresh" />
            {t('errors.retry')}
          </button>
        </div>
      ) : null}
      {!dashboard.data && !dashboard.isError ? <Skeleton /> : null}
      {dashboard.data ? <Counts data={dashboard.data} lang={lang} isAdmin={isAdmin} /> : null}
    </Page>
  );
}

function Skeleton() {
  return (
    <div className="dash" aria-busy="true">
      <div className="panel dash-skeleton" aria-hidden="true" />
      <div className="panel dash-skeleton" aria-hidden="true" />
    </div>
  );
}

function Counts({ data, lang, isAdmin }: { data: Dashboard; lang: Lang; isAdmin: boolean }) {
  const { t } = useTranslation();
  const count = (n: number) => formatNumber(n, lang);
  const status = (api: string) => data.byStatus[api] ?? 0;
  const largest = Math.max(1, ...data.byCategory.map((c) => c.count));
  const isEmpty = data.total === 0;

  return (
    <div className="dash">
      <section className="panel total" aria-labelledby="dash-total">
        <h2 id="dash-total" className="help">{t('total')}</h2>
        <div className="v num-t">{count(data.total)}</div>
        <div className="stack" role="img" aria-label={STATUSES.map((s) => `${t(s.key)} ${count(status(s.api))}`).join(', ')}>
          {STATUSES.map((s) => (
            <span key={s.api} aria-hidden="true" className={`seg ${s.css}`} style={{ width: `${data.total ? (status(s.api) / data.total) * 100 : 0}%` }} />
          ))}
        </div>
        <div className="st-rows">
          <h2 id="dash-status" className="help">{t('bySt')}</h2>
          <ul aria-labelledby="dash-status" className="plain">
            {STATUSES.map((s) => (
              <li key={s.api} className="st-row">
                <span className={`badge ${s.css}`}><span className={`shape ${s.css}`} aria-hidden="true" />{t(s.key)}</span>
                <b className="num-t">{count(status(s.api))}</b>
              </li>
            ))}
          </ul>
        </div>
        {isEmpty ? (
          <div className="dash-empty">
            <p>{t('dashEmpty')}</p>
            {isAdmin ? (
              <Link className="btn primary" to="/assets/new">
                <Icon name="plus" />
                {t('add')}
              </Link>
            ) : null}
          </div>
        ) : null}
      </section>
      <section className="panel" aria-labelledby="dash-cat">
        <h2 id="dash-cat">{t('byCat')}</h2>
        <ul aria-labelledby="dash-cat" className="bars plain">
          {data.byCategory.map((c) => (
            <li key={c.id} className="bar">
              <bdi>{categoryName(c, lang)}</bdi>
              <span className="track"><span className="fill" style={{ width: `${(c.count / largest) * 100}%` }} /></span>
              <b className="num-t">{count(c.count)}</b>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}

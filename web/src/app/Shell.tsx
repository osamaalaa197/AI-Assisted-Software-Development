// AppShell (design-system catalogue): header with navigation, language switch, user and sign-out; bottom tab
// bar on mobile (ui-spec §3). Converted from the prototype's shell() (G2 v1.4.4), CR (proposal) parts left out.
import { useTranslation } from 'react-i18next';
import { Link, Outlet, useLocation } from 'react-router';
import { useSession } from '../features/auth/hooks/useSession';
import { initials } from '../shared/lib/text';
import { setLang, type Lang } from '../shared/lib/i18n';
import { Icon, type IconName } from '../shared/ui/Icon';
import '../shared/ui/button.css';
import './shell.css';

type NavItem = { to: string; label: string; icon: IconName; active: boolean };

/** Which top-level section is active: the assets section covers list, map, details and edit; "add" its own. */
function section(path: string) {
  if (path === '/assets/new') return 'add';
  if (path === '/map' || path.startsWith('/assets')) return 'assets';
  if (path.startsWith('/categories')) return 'categories';
  if (path.startsWith('/users')) return 'users';
  return path === '/' ? 'dashboard' : '';
}

export function Shell() {
  const { t, i18n } = useTranslation();
  const session = useSession();
  const admin = session.role === 'ADMIN';
  const active = section(useLocation().pathname);
  const lang = i18n.language as Lang;
  const other: Lang = lang === 'ar' ? 'en' : 'ar';

  const nav: NavItem[] = [
    { to: '/', label: t('dashboard'), icon: 'dash', active: active === 'dashboard' },
    { to: '/assets', label: t('assets'), icon: 'map', active: active === 'assets' },
    ...(admin
      ? [
          { to: '/categories', label: t('categories'), icon: 'tag' as const, active: active === 'categories' },
          { to: '/users', label: t('users'), icon: 'users' as const, active: active === 'users' },
        ]
      : []),
  ];
  const link = (item: NavItem, className = '') => (
    <Link key={item.to} to={item.to} className={[className, item.active ? 'active' : ''].join(' ').trim()}
      aria-current={item.active ? 'page' : undefined}>
      <Icon name={item.icon} />
      {item.label}
    </Link>
  );

  return (
    <>
      <header className="top">
        <Link className="brand" to="/">
          <span className="mark"><Icon name="pin" /></span>
          <span>{t('app')}</span>
        </Link>
        <nav className="main" aria-label={t('mainNav')}>
          {nav.map((item) => link(item))}
        </nav>
        <div className="hdr-actions">
          {admin ? (
            <Link className="btn primary sm hide-m" to="/assets/new"><Icon name="plus" />{t('add')}</Link>
          ) : null}
          <button type="button" className="btn sm" lang={other} aria-label={t('lang')} onClick={() => void setLang(other)}>
            <Icon name="globe" />
            <span className="hide-m">{t('lang')}</span>
          </button>
          <div className="who">
            <span className="avatar" aria-hidden="true">{initials(session.fullName)}</span>
            <span className="meta"><bdi>{session.fullName}</bdi><small>{t(session.role)}</small></span>
          </div>
          <Link className="icon-btn" to="/login" title={t('signout')} aria-label={t('signout')}>
            <Icon name="out" flip />
          </Link>
        </div>
      </header>
      <main>
        <Outlet />
      </main>
      <nav className="tabbar" aria-label={t('mainNav')}>
        {link(nav[0]!)}
        {link(nav[1]!)}
        {admin ? (
          <>
            <Link to="/assets/new" className={active === 'add' ? 'fab active' : 'fab'} aria-current={active === 'add' ? 'page' : undefined}>
              <span className="c"><Icon name="plus" /></span>
              {t('add')}
            </Link>
            {nav.slice(2).map((item) => link(item))}
          </>
        ) : null}
      </nav>
    </>
  );
}

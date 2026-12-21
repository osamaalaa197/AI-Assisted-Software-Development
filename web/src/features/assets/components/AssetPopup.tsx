// Map popup content (FR-25, ui-spec §4 Popup): photo (or "No photo"), number, name, category, status badge and
// "View details". A React component rendered into Leaflet's popup node by a portal, so it shares the router, the
// query cache and the language. The asset is fetched when the popup opens (task-specs T-13 Q7) with Retry.
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { errorKey } from '../../../shared/api/errors';
import { categoryName } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { Icon } from '../../../shared/ui/Icon';
import { ListIcon } from './ListIcons';
import { assetKey, fetchAsset } from '../api/assets';
import { STATUS_LABEL } from '../lib/filters';

export function AssetPopup({ id }: { id: number }) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const asset = useQuery({ queryKey: assetKey(id), queryFn: () => fetchAsset(id) });

  if (asset.isError) {
    return (
      <div className="pop" role="alert">
        <span>{t(errorKey(asset.error))}</span>
        <button type="button" className="btn sm" onClick={() => void asset.refetch()}>
          <Icon name="refresh" />
          {t('errors.retry')}
        </button>
      </div>
    );
  }
  if (!asset.data) return <div className="pop" aria-busy="true"><div className="pop-skel" /></div>;

  const a = asset.data;
  const key = STATUS_LABEL[a.status as keyof typeof STATUS_LABEL];
  return (
    <div className="pop">
      {a.hasPhoto
        ? <img className="pop-photo" src={`/api/assets/${a.id}/photo?v=${a.version}`} alt={t('photo')} loading="lazy" />
        : <div className="pop-photo none">{t('noPhoto')}</div>}
      <span className="meta"><span className="num-t" dir="ltr">{a.assetNumber}</span> · <bdi>{categoryName(a.category, lang)}</bdi></span>
      <strong><bdi>{a.name}</bdi></strong>
      <span className={`badge ${key}`}><span className={`shape ${key}`} aria-hidden="true" />{t(key)}</span>
      <Link to={`/assets/${a.id}`}>
        {t('details')}
        <ListIcon name="fwd" flip />
      </Link>
    </div>
  );
}

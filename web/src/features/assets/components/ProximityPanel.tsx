// SCR-08 proximity warning inside the asset form (ui-spec §4 Proximity panel, §6; task-specs T-10 Q4–Q9).
// The check asks GET /assets/nearby with the point, the category and — when editing — the asset's own id (excludeId).
// It runs on load of a saved location, on every placement and on a category change, and only when there is a location.
// The answer is keyed on (lat, lng, categoryId, excludeId): an older answer can never replace a newer one (Q5).
// A warning never blocks saving (DD-04, Q30): the panel only lists; the list is shown as text (TC-065).
import { useQuery } from '@tanstack/react-query';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatDistance } from '../../../shared/lib/format';
import { Icon } from '../../../shared/ui/Icon';
import { fetchNearby, type NearbyAnswer } from '../api/assets';
import type { Location } from './LocationPicker';
import './asset-form.css';

/** The list is capped by the API at 20 items (T-10 Q8); reaching the cap says so. */
const CAP = 20;

export type Proximity = ReturnType<typeof useNearby>;

/** The proximity answer for the current point and category; disabled without a location or a category. */
export function useNearby(location: Location | null, categoryId: number | null, excludeId: number | null) {
  return useQuery<NearbyAnswer>({
    queryKey: ['assets', 'nearby', location?.lat, location?.lng, categoryId, excludeId],
    queryFn: () => fetchNearby(location!.lat, location!.lng, categoryId!, excludeId),
    enabled: location !== null && categoryId !== null,
    retry: false,
  });
}

type Props = { location: Location | null; categoryId: number | null; proximity: Proximity };

export function ProximityPanel({ location, categoryId, proximity }: Props) {
  const { t, i18n } = useTranslation();
  const headingId = useId();
  if (!location) return null; // no location, nothing to check (T-10 Q4)

  if (categoryId === null) {
    return <div className="prox note" role="status"><Icon name="pin" />{t('proxNeedCat')}</div>;
  }
  if (proximity.isPending) {
    return <div className="prox note" role="status"><Icon name="pin" />{t('errors.proxChecking')}</div>;
  }
  if (proximity.isError || !proximity.data) {
    return <div className="prox note" role="status"><Icon name="alert" />{t('errors.proxFailed')}</div>;
  }

  const items = proximity.data.nearby;
  if (items.length === 0) {
    return <div className="prox note ok" role="status"><Icon name="pin" />{t('proxNone')}</div>;
  }

  return (
    <section className="prox note warn" aria-labelledby={headingId}>
      <Icon name="alert" />
      <div className="prox-body">
        <p id={headingId} className="prox-h">{t('errors.proxCount', { n: items.length })}</p>
        <ul className="prox-list">
          {items.map((item) => (
            <li key={item.id} className="prox-item">
              <span className="num-t" dir="ltr">{item.assetNumber}</span>
              <bdi>{item.name}</bdi>
              <span className="num-t" dir="ltr">{`${formatDistance(Number(item.distanceM), i18n.language === 'en' ? 'en' : 'ar')} ${t('m')}`}</span>
              <a className="prox-open" href={`/assets/${item.id}`} target="_blank" rel="noopener noreferrer">
                {t('open')}
                <Icon name="external" />
                <span className="sr-only">{` (${t('errors.proxNewTab')})`}</span>
              </a>
            </li>
          ))}
        </ul>
        {items.length === CAP ? <p className="prox-cap">{t('errors.proxCapped')}</p> : null}
      </div>
    </section>
  );
}

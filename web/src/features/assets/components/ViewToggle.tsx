// List ⇄ Map toggle of the page header (prototype `.seg`, SCR-03/04; task-specs T-13 Q12). It navigates to the other
// screen with the same filters in the URL (the page number is dropped: the map has no pages) and adds a history entry,
// so Back returns to the previous view.
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router';
import { Icon } from '../../../shared/ui/Icon';
import { SegmentedToggle } from '../../../shared/ui/SegmentedToggle';
import { toQuery, type Filters } from '../lib/filters';

export type View = 'map' | 'list';

export function ViewToggle({ view, filters }: { view: View; filters: Filters }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const go = (next: View) => {
    if (next === view) return;
    const query = toQuery({ ...filters, page: 1 }).toString();
    void navigate(`${next === 'map' ? '/map' : '/assets'}${query ? `?${query}` : ''}`);
  };
  return (
    <SegmentedToggle<View>
      label={t('viewMode')}
      value={view}
      onChange={go}
      options={[
        { value: 'map', label: t('map'), icon: <Icon name="map" /> },
        { value: 'list', label: t('list'), icon: <Icon name="list" /> },
      ]}
    />
  );
}

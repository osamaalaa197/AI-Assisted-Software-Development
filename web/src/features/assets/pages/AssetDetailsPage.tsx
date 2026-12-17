// SCR-05 Asset details (SCR-07 archive confirm is its dialog) — empty state in T-03; converted by T-11.
// The heading becomes the asset name there; the tab title follows the prototype ("Assets · GeoAssets").
import { useTranslation } from 'react-i18next';
import { Page } from '../../../shared/ui/Page';

export function AssetDetailsPage() {
  const { t } = useTranslation();
  return <Page title={t('assets')} heading={t('details')} />;
}

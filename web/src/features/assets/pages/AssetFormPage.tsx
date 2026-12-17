// SCR-06 Asset form (SCR-08 location picker inside) — empty state in T-03; converted by T-09.
import { useTranslation } from 'react-i18next';
import { Page } from '../../../shared/ui/Page';

export function AssetFormPage({ mode }: { mode: 'new' | 'edit' }) {
  const { t } = useTranslation();
  return <Page title={t(mode === 'new' ? 'newAsset' : 'editAsset')} />;
}

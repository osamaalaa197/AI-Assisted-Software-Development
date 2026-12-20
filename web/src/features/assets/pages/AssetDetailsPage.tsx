// SCR-05 Asset details (SCR-07 archive confirmation is its dialog), converted from the G2 prototype `scrDetails`
// (FR-14, FR-15, FR-33, TC-034, TC-046–TC-049; task-specs T-11). Admins get Edit and Delete; a Viewer sees the fields
// only (the server enforces the same rules). An archived or unknown asset is the 404 page (api-contract, TC-048).
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation, useNavigate, useParams } from 'react-router';
import { ApiError } from '../../../shared/api/client';
import { categoryName, formatCoordinates, formatDate } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import '../../../shared/ui/button.css';
import { EmptyState } from '../../../shared/ui/EmptyState';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Icon } from '../../../shared/ui/Icon';
import { Page } from '../../../shared/ui/Page';
import { Toast, toastOf, type ToastMessage } from '../../../shared/ui/Toast';
import { assetKey, fetchAsset, fetchSessionRole, SESSION_ROLE_KEY } from '../api/assets';
import { ArchiveAssetDialog } from '../details/ArchiveAssetDialog';
import { AssetMiniMap } from '../details/AssetMiniMap';
import { CopyIcon } from '../details/DetailsIcons';
import { resultToastOf } from '../details/toastState';
import { STATUS_LABEL } from '../lib/filters';
import './asset-list.css';

// Remounted on every navigation, so a result toast handed over in router state is read once, on mount.
export function AssetDetailsPage() {
  const location = useLocation();
  return <AssetDetails key={location.key} />;
}

function AssetDetails() {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const { id: rawId } = useParams();
  const id = Number(rawId);
  const role = useQuery({ queryKey: SESSION_ROLE_KEY, queryFn: fetchSessionRole });
  const navigate = useNavigate();
  const location = useLocation();
  const queryClient = useQueryClient();
  const query = useQuery({ queryKey: assetKey(id), queryFn: () => fetchAsset(id), enabled: Number.isInteger(id) && id > 0 });
  // A save hands its result over in router state (ui-spec §4 toast).
  const [toast, setToast] = useState<ToastMessage | null>(() => {
    const handed = resultToastOf(location.state);
    return handed?.key === 'saved' ? toastOf(t('saved', { n: handed.n })) : null;
  });
  // The control that opened the archive dialog (focus returns there); null = dialog closed.
  const [dialogOpener, setDialogOpener] = useState<HTMLElement | null>(null);

  const copy = (number: string) => {
    const written = navigator.clipboard ? navigator.clipboard.writeText(number) : Promise.reject(new Error('no clipboard'));
    written.then(() => setToast(toastOf(t('copied'))), () => setToast(toastOf(number)));
  };

  if (query.error instanceof ApiError && query.error.status === 404 || !Number.isInteger(id) || id <= 0) {
    return (
      <Page title={t('notFound')} heading={t('notFound')}>
        <EmptyState icon="search" title="404" page action={<Link className="btn" to="/assets">{t('assets')}</Link>} />
      </Page>
    );
  }
  if (query.error) {
    return (
      <Page title={t('details')}>
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      </Page>
    );
  }
  if (query.isPending || !query.data) {
    return (
      <Page title={t('details')}>
        <div className="skeleton" aria-busy="true">
          {Array.from({ length: 4 }, (_, i) => <div key={i} className="skeleton-row" />)}
        </div>
      </Page>
    );
  }

  const asset = query.data;
  const admin = role.data?.role === 'ADMIN';
  const key = STATUS_LABEL[asset.status as keyof typeof STATUS_LABEL];

  return (
    <Page
      title={asset.assetNumber}
      heading={asset.name}
      actions={admin ? (
        <div className="details-actions">
          <Link className="btn" to={`/assets/${asset.id}/edit`}><Icon name="edit" />{t('edit')}</Link>
          <button className="btn danger" type="button" onClick={(event) => setDialogOpener(event.currentTarget)}>
            <Icon name="trash" />{t('del')}
          </button>
        </div>
      ) : null}
    >
      <Toast message={toast} onDone={() => setToast(null)} />
      <div className="details-num help num-t">
        {asset.assetNumber}
        <button className="icon-btn copy-btn" type="button" title={t('copy')} aria-label={t('copy')} onClick={() => copy(asset.assetNumber)}>
          <CopyIcon />
        </button>
      </div>
      <div className="details-grid">
        <section className="panel">
          <dl className="dl">
            <dt>{t('status')}</dt>
            <dd><span className={`badge ${key}`}><span className={`shape ${key}`} aria-hidden="true" />{t(key)}</span></dd>
            <dt>{t('cat')}</dt>
            <dd>{categoryName(asset.category, lang)}</dd>
            <dt>{t('num')}</dt>
            <dd className="num-t">{asset.assetNumber}</dd>
            <dt>{t('reg')}</dt>
            <dd className="num-t">{formatDate(asset.registeredAt, lang)}</dd>
            <dt>{t('location')}</dt>
            <dd><bdi dir="ltr" className="num-t">{formatCoordinates(asset.lat, asset.lng)}</bdi></dd>
            <dt>{t('notes')}</dt>
            <dd>{asset.notes ? asset.notes : <span className="help">—</span>}</dd>
          </dl>
        </section>
        <section className="panel">
          {asset.hasPhoto
            ? <img className="details-photo" src={`/api/assets/${asset.id}/photo?v=${asset.version}`} alt={t('photo')} />
            : <div className="details-nophoto">{t('noPhoto')}</div>}
          <AssetMiniMap lat={asset.lat} lng={asset.lng} shape={key} label={t('location')} />
        </section>
      </div>
      {dialogOpener ? (
        <ArchiveAssetDialog
          asset={asset}
          opener={dialogOpener}
          onClose={() => setDialogOpener(null)}
          onArchived={() => {
            void queryClient.invalidateQueries({ queryKey: ['assets'] });
            void navigate('/assets', { state: { toast: { key: 'deleted', n: asset.assetNumber } } });
          }}
        />
      ) : null}
    </Page>
  );
}

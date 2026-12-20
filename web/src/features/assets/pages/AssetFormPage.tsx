// SCR-06 Asset form (SCR-08 location picker inside), converted from the G2 prototype (v1.4.4) `scrForm`
// (FR-09–FR-13, FR-20–FR-22; task-specs T-09). Admin only (route guard). New: POST; edit: PUT with the `version`
// of the loaded Asset (T-08 Q1) — a stale version answers CONFLICT with a Reload action (T-09 Q9).
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useNavigate, useParams } from 'react-router';
import type { ErrorKey } from '../../../shared/api/errors';
import { Icon } from '../../../shared/ui/Icon';
import { ErrorState } from '../../../shared/ui/ErrorState';
import { Page } from '../../../shared/ui/Page';
import { Toast, toastOf, type ToastMessage } from '../../../shared/ui/Toast';
import '../../../shared/ui/button.css';
import '../../../shared/ui/note.css';
import { EmptyState } from '../../../shared/ui/EmptyState';
import { ApiError } from '../../../shared/api/client';
import { assetKey, CATEGORIES_KEY, createAsset, fetchAsset, fetchCategories, updateAsset, type Asset, type CategoryOption } from '../api/assets';
import { AssetFields, type FieldValues } from '../components/AssetFields';
import { LocationPicker, type Location } from '../components/LocationPicker';
import { ProximityPanel, useNearby } from '../components/ProximityPanel';
import { PhotoField } from '../components/PhotoField';
import { buildBody, checkPhoto, placeError, validate, type Errors } from '../lib/assetForm';
import '../components/asset-form.css';

/** Asset not found (prototype 404 in scrDetails): explains itself and offers a way back. */
function NotFound() {
  const { t } = useTranslation();
  return <EmptyState page icon="search" title="404" text={t('notFound')} action={<Link className="btn" to="/assets">{t('assets')}</Link>} />;
}

export function AssetFormPage({ mode }: { mode: 'new' | 'edit' }) {
  const { t } = useTranslation();
  const params = useParams();
  const id = mode === 'edit' ? Number(params.id) : null;
  const [formKey, setFormKey] = useState(0);
  const categories = useQuery({ queryKey: CATEGORIES_KEY, queryFn: fetchCategories });
  const asset = useQuery({
    queryKey: assetKey(id ?? 0),
    queryFn: () => fetchAsset(id!),
    enabled: id !== null,
    retry: false,
  });

  if (id !== null && !Number.isInteger(id)) return <NotFound />;
  if (asset.error instanceof ApiError && asset.error.status === 404) return <NotFound />;
  const failed = categories.error ?? asset.error;
  if (failed) {
    return (
      <Page title={t(mode === 'new' ? 'newAsset' : 'editAsset')}>
        <ErrorState error={failed} onRetry={() => void Promise.all([categories.refetch(), id !== null ? asset.refetch() : null])} />
      </Page>
    );
  }
  if (!categories.data || (id !== null && !asset.data)) return <Page title={t(mode === 'new' ? 'newAsset' : 'editAsset')} />;

  const reload = async () => {
    await asset.refetch();
    setFormKey((n) => n + 1); // a fresh form from the latest version
  };
  return <AssetForm key={formKey} asset={asset.data ?? null} categories={categories.data} onReload={reload} />;
}

function AssetForm({ asset, categories, onReload }: {
  asset: Asset | null;
  categories: CategoryOption[];
  onReload: () => Promise<void>;
}) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const form = useRef<HTMLFormElement>(null);
  const [values, setValues] = useState<FieldValues>({
    name: asset?.name ?? '',
    categoryId: asset ? String(asset.category.id) : '',
    status: asset?.status ?? 'GOOD',
    notes: asset?.notes ?? '',
  });
  const [location, setLocation] = useState<Location | null>(asset ? { lat: asset.lat, lng: asset.lng } : null);
  // The same-category check (T-10): asks with the point, the category and, when editing, the asset's own id.
  const categoryNumber = values.categoryId ? Number(values.categoryId) : null;
  const proximity = useNearby(location, categoryNumber, asset?.id ?? null);
  const [photo, setPhoto] = useState<File | null>(null);
  const [removed, setRemoved] = useState(false);
  const [errors, setErrors] = useState<Errors>({});
  const [conflict, setConflict] = useState(false);
  const [toast, setToast] = useState<ToastMessage | null>(null);
  const [focusError, setFocusError] = useState(0);

  const showFirstError = () => {
    // After a failed save, focus goes to the first field with an error (RV-AR-13).
    setTimeout(() => form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(), 0);
    setFocusError((n) => n + 1);
  };

  const save = useMutation({
    mutationFn: () => {
      const body = buildBody({ ...values, location }, photo, asset ? { version: asset.version, removePhoto: removed } : undefined);
      return asset ? updateAsset(asset.id, body) : createAsset(body);
    },
    onSuccess: async (saved) => {
      await queryClient.invalidateQueries({ queryKey: ['assets'] });
      // The details page shows "Asset {n} saved" (ui-spec §4 toast, prototype text; task-specs T-11 Q1).
      void navigate(`/assets/${saved.id}`, { state: { toast: { key: 'saved', n: saved.assetNumber } } });
    },
    onError: (error) => {
      const placed = placeError(error);
      setErrors(placed.fields);
      setConflict(placed.conflict);
      if (placed.toast) setToast(toastOf(t(placed.toast satisfies ErrorKey), 'error'));
      showFirstError();
    },
  });

  const submit = (event: React.FormEvent) => {
    event.preventDefault();
    if (save.isPending) return;
    const found = validate({ ...values, location });
    setErrors(found);
    setConflict(false);
    if (Object.keys(found).length > 0) {
      showFirstError();
      return;
    }
    save.mutate();
  };

  const pick = (file: File) => {
    const problem = checkPhoto(file);
    setErrors((e) => ({ ...e, photo: problem ?? undefined }));
    if (!problem) {
      setPhoto(file);
      setRemoved(false);
    } else {
      setPhoto(null);
    }
  };
  const remove = () => {
    setPhoto(null);
    setRemoved(true);
    setErrors((e) => ({ ...e, photo: undefined }));
  };
  const savedUrl = asset?.hasPhoto && !removed ? `/api/assets/${asset.id}/thumbnail` : null;
  const back = asset ? `/assets/${asset.id}` : '/assets';
  const title = asset ? `${t('editAsset')}: ${asset.name}` : t('newAsset');

  return (
    <>
      <Link className="back" to={back}>{asset ? <bdi>{asset.name}</bdi> : t('assets')}</Link>
      <Page title={title} heading={t(asset ? 'editAsset' : 'newAsset')}>
        <form ref={form} noValidate className="form-grid" onSubmit={submit} data-focus={focusError}>
          <section className="panel">
            <div className="field">
              <span className="lbl">{t('num')}</span>
              <div className="ro num-t">{asset ? asset.assetNumber : t('auto')}</div>
            </div>
            <AssetFields values={values} errors={errors} categories={categories}
              onChange={(patch) => setValues((v) => ({ ...v, ...patch }))} />
            <PhotoField file={photo} savedUrl={savedUrl} error={errors.photo} onPick={pick} onRemove={remove} />
          </section>
          <section className="panel">
            <LocationPicker value={location} error={errors.location} nearby={proximity.data?.nearby} onChange={(point) => {
              setLocation(point);
              setErrors((e) => ({ ...e, location: undefined }));
            }} />
            <ProximityPanel location={location} categoryId={categoryNumber} proximity={proximity} />
            {conflict ? (
              <div className="note err-n" role="alert">
                <Icon name="alert" />
                <span>{t('errors.CONFLICT')}</span>
                <button type="button" className="btn sm" onClick={() => void onReload()}>
                  <Icon name="refresh" />
                  {t('errors.reload')}
                </button>
              </div>
            ) : null}
            <div className="form-actions">
              <Link className="btn" to={back}>{t('cancel')}</Link>
              <button type="submit" className="btn primary" disabled={save.isPending}>{t('save')}</button>
            </div>
          </section>
        </form>
      </Page>
      <Toast message={toast} onDone={() => setToast(null)} />
    </>
  );
}

// SCR-07 archive confirmation (design-system "Destructive confirm"; ui-spec §13): names the asset, Enter = Delete.
// The API archives the asset (DELETE with If-Match, task-specs T-11). A stale version shows the CONFLICT text of
// ui-spec §6; any other failure shows "Could not delete asset" and keeps the dialog open (D-57 Q3). Text is rendered as text.
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Trans, useTranslation } from 'react-i18next';
import { ApiError } from '../../../shared/api/client';
import { Dialog } from '../../../shared/ui/Dialog';
import '../../../shared/ui/note.css';
import { archiveAsset, type Asset } from '../api/assets';

export function ArchiveAssetDialog({ asset, opener, onClose, onArchived }: {
  asset: Asset;
  opener: HTMLElement | null;
  onClose: () => void;
  onArchived: () => void;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const archive = useMutation({
    mutationFn: () => archiveAsset(asset.id, asset.version),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['assets'] });
      onArchived();
    },
  });

  const error = archive.error;
  const message = error
    ? (error instanceof ApiError && error.problem?.code === 'CONFLICT' ? t('errors.CONFLICT') : t('errors.ARCHIVE_FAILED'))
    : undefined;

  return (
    <Dialog title={t('delQ')} submitLabel={t('del')} danger busy={archive.isPending} onSubmit={() => archive.mutate()} onClose={onClose} opener={opener}>
      <p className="dlg-item"><strong><bdi>{asset.name}</bdi></strong></p>
      <p>
        <Trans i18nKey="delBody" values={{ n: asset.assetNumber }} components={[<span />, <span className="num-t" />]} />
      </p>
      {message ? <div className="note err-n" role="alert">{message}</div> : null}
    </Dialog>
  );
}

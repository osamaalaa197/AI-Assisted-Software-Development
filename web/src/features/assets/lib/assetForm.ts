// Validation and error placement of the asset form (ui-spec §6, task-specs T-09). The browser checks only what
// the server checks too and gives the same message (T-09 Q8: photo type and size); the server stays authoritative.
import { ApiError } from '../../../shared/api/client';
import { errorKey, type ErrorKey } from '../../../shared/api/errors';

export const NAME_MAX = 100;
export const NOTES_MAX = 1000;
export const PHOTO_MAX_BYTES = 5 * 1024 * 1024; // 5 MiB (T-08 Q6)

export type FieldName = 'name' | 'categoryId' | 'status' | 'notes' | 'photo' | 'location';
export type Errors = { [F in FieldName]?: ErrorKey | undefined };

export type FormValues = {
  name: string;
  categoryId: string;
  status: string;
  notes: string;
  location: { lat: number; lng: number } | null;
};

export function validate(values: FormValues): Errors {
  const errors: Errors = {};
  const name = values.name.trim();
  if (!name) errors.name = 'errors.REQUIRED.general';
  else if (name.length > NAME_MAX) errors.name = 'errors.MAX_LENGTH.name';
  if (!values.categoryId) errors.categoryId = 'errors.REQUIRED.general';
  if (!values.status) errors.status = 'errors.REQUIRED.general';
  if (values.notes.length > NOTES_MAX) errors.notes = 'errors.MAX_LENGTH.notes';
  if (!values.location) errors.location = 'errors.REQUIRED.location';
  return errors;
}

/** JPG or PNG up to 5 MiB, the same two rows the server answers with (PHOTO_TYPE, PHOTO_SIZE). */
export function checkPhoto(file: File): ErrorKey | null {
  if (file.type !== 'image/jpeg' && file.type !== 'image/png') return 'errors.PHOTO_TYPE';
  if (file.size > PHOTO_MAX_BYTES) return 'errors.PHOTO_SIZE';
  return null;
}

/** Multipart body of POST / PUT (api-contract): coordinates as plain decimals; PUT adds `version` and `removePhoto`. */
export function buildBody(values: FormValues, photo: File | null, edit?: { version: number; removePhoto: boolean }): FormData {
  const body = new FormData();
  body.set('name', values.name.trim());
  body.set('categoryId', values.categoryId);
  body.set('status', values.status);
  body.set('lat', String(values.location!.lat));
  body.set('lng', String(values.location!.lng));
  body.set('notes', values.notes);
  if (photo) body.set('photo', photo);
  if (edit) {
    body.set('version', String(edit.version));
    // A new photo wins over "remove" (T-08 Q5): the photo is replaced, not removed.
    if (edit.removePhoto && !photo) body.set('removePhoto', 'true');
  }
  return body;
}

export type Placed = { fields: Errors; conflict: boolean; toast: ErrorKey | null };

const FIELD_OF_API: Record<string, FieldName> = {
  name: 'name', categoryId: 'categoryId', status: 'status', notes: 'notes', photo: 'photo', lat: 'location', lng: 'location',
};

/** Where a failed save is shown: field codes under their field, OUTSIDE_KSA under Location, CONFLICT as the Reload notice. */
export function placeError(error: unknown): Placed {
  if (error instanceof ApiError) {
    if (error.status === 401 || error.status === 403) return { fields: {}, conflict: false, toast: null };
    if (error.problem?.code === 'CONFLICT') return { fields: {}, conflict: true, toast: null };
    if (error.problem?.code === 'OUTSIDE_KSA') return { fields: { location: 'errors.OUTSIDE_KSA' }, conflict: false, toast: null };
    const fields: Errors = {};
    for (const api of Object.keys(error.problem?.errors ?? {})) {
      const field = FIELD_OF_API[api];
      if (field && !fields[field]) fields[field] = errorKey(error, api);
    }
    if (Object.keys(fields).length > 0) return { fields, conflict: false, toast: null };
    // A 413 is the photo (api-contract: upload above 6 MB), shown under the photo field.
    if (error.status === 413) return { fields: { photo: 'errors.http413' }, conflict: false, toast: null };
  }
  return { fields: {}, conflict: false, toast: errorKey(error) };
}

// A result toast handed to the next screen in router state (ui-spec §4 toast: 4 s; prototype `toast()` after a save or
// an archive). `saved` is shown on the details page after a save; `deleted` on the list after an archive.
export type ResultToast = { key: 'saved' | 'deleted'; n: string };

/** The toast in a router state, or null. Anything else in the state is ignored. */
export function resultToastOf(state: unknown): ResultToast | null {
  if (typeof state !== 'object' || state === null || !('toast' in state)) return null;
  const toast = (state as { toast: unknown }).toast;
  if (typeof toast !== 'object' || toast === null) return null;
  const { key, n } = toast as { key?: unknown; n?: unknown };
  return (key === 'saved' || key === 'deleted') && typeof n === 'string' ? { key, n } : null;
}

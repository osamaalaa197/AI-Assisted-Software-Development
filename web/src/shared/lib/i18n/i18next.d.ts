// Typed keys: t('…') with a key that has no message fails `tsc`, so the build (task-specs T-03).
import type ar from './ar.json';

declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'translation';
    resources: { translation: typeof ar };
  }
}

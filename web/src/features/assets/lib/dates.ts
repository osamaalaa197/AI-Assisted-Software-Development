// Date typing for the registration range (TC-057, FR-29, prototype `dmyToIso`): day, month, year in one of
// `01/03/2026`, `1.3.2026`, `01-03-2026`, `01 03 2026` or `01032026`, with Arabic-Indic digits too; the answer is
// the ISO calendar date the API takes. A date that does not exist (`31/02/2026`) is refused.
import { localDigits } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';

const toLatinDigits = (text: string) =>
  text.replace(/[٠-٩]/g, (d) => String(d.charCodeAt(0) - 0x660)).replace(/[۰-۹]/g, (d) => String(d.charCodeAt(0) - 0x6f0));

/** '' for blank input, `null` when it is not a real date, else `YYYY-MM-DD`. */
export function typedDateToIso(text: string): string | null {
  const value = toLatinDigits(text).trim();
  if (!value) return '';
  const match = value.match(/^(\d{1,2})[/.\-\s](\d{1,2})[/.\-\s](\d{4})$/) ?? value.match(/^(\d{2})(\d{2})(\d{4})$/);
  if (!match) return null;
  const [day, month, year] = [Number(match[1]), Number(match[2]), Number(match[3])];
  const date = new Date(Date.UTC(year, month - 1, day));
  if (date.getUTCFullYear() !== year || date.getUTCMonth() !== month - 1 || date.getUTCDate() !== day) return null;
  return `${String(year).padStart(4, '0')}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
}

/** ISO date → `DD/MM/YYYY` in the UI language's digits. */
export const isoToTyped = (iso: string, lang: Lang) =>
  iso ? localDigits(iso.split('-').reverse().join('/'), lang) : '';

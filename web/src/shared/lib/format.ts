// Formatting rules of ui-spec §7 and §13 (D-11, Q62, RV-AR-19), the prototype's fmtN / fmtD / hm / fmtM:
// digits follow the UI language (Arabic-Indic in Arabic, Western in English); dates DD/MM/YYYY and times HH:mm
// in Asia/Riyadh; distances in metres with one decimal; asset numbers and coordinates always Latin.
import type { Lang } from './i18n';

const TIME_ZONE = 'Asia/Riyadh';
const locale = (lang: Lang) => (lang === 'ar' ? 'ar-SA' : 'en-US');
const ARABIC_INDIC = '٠١٢٣٤٥٦٧٨٩';

/** Western digits → the UI language's digits (text other than digits unchanged). */
export function localDigits(text: string, lang: Lang): string {
  return lang === 'ar' ? text.replace(/[0-9]/g, (d) => ARABIC_INDIC[Number(d)]!) : text;
}

export function formatNumber(value: number, lang: Lang): string {
  return value.toLocaleString(locale(lang));
}

function parts(date: Date, options: Intl.DateTimeFormatOptions) {
  const list = new Intl.DateTimeFormat('en-GB', { timeZone: TIME_ZONE, ...options }).formatToParts(date);
  return Object.fromEntries(list.map((p) => [p.type, p.value]));
}

/** DD/MM/YYYY of the Riyadh calendar day. */
export function formatDate(value: Date | string, lang: Lang): string {
  const p = parts(new Date(value), { day: '2-digit', month: '2-digit', year: 'numeric' });
  return localDigits(`${p.day}/${p.month}/${p.year}`, lang);
}

/** HH:mm (24 h) in Riyadh time. */
export function formatTime(value: Date | string, lang: Lang): string {
  const p = parts(new Date(value), { hour: '2-digit', minute: '2-digit', hour12: false });
  return localDigits(`${p.hour}:${p.minute}`, lang);
}

/** Distance in metres, always one decimal («٣٫٢» / "3.2"). */
export function formatDistance(metres: number, lang: Lang): string {
  return metres.toLocaleString(locale(lang), { minimumFractionDigits: 1, maximumFractionDigits: 1 });
}

/** Coordinates are identifiers people copy: Latin digits, six decimals, in both languages. */
export function formatCoordinates(lat: number, lng: number): string {
  return `${lat.toFixed(6)}, ${lng.toFixed(6)}`;
}

/** Category name in the UI language (TC-064). */
export function categoryName(category: { nameAr: string; nameEn: string }, lang: Lang): string {
  return lang === 'ar' ? category.nameAr : category.nameEn;
}

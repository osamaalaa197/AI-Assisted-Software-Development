// i18n setup (ADR-005: react-i18next). Strings come only from ar.json / en.json, written by
// web/scripts/extract-strings.mjs from the prototype and ui-spec §6 — never typed by hand (task-specs T-03).
import i18next from 'i18next';
import { initReactI18next } from 'react-i18next';
import { formatNumber } from '../format';
import ar from './ar.json';
import en from './en.json';

export type Lang = 'ar' | 'en';
export const LANGS: readonly Lang[] = ['ar', 'en'];
const STORAGE_KEY = 'ga_lang';

/** Stored language, Arabic by default; storage can be unavailable (private mode), so every access is guarded. */
export function storedLang(): Lang {
  try {
    const value = localStorage.getItem(STORAGE_KEY);
    return value === 'en' ? 'en' : 'ar';
  } catch {
    return 'ar';
  }
}

function storeLang(lang: Lang) {
  try {
    localStorage.setItem(STORAGE_KEY, lang);
  } catch {
    // Not persisted: the choice still applies to this page.
  }
}

/** `lang` and `dir` on <html> (ui-spec §3, §8). */
export function applyDocumentLang(lang: Lang) {
  document.documentElement.lang = lang;
  document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
}

export async function setLang(lang: Lang) {
  storeLang(lang);
  applyDocumentLang(lang);
  await i18next.changeLanguage(lang);
}

export function initI18n(lang: Lang = storedLang()) {
  applyDocumentLang(lang);
  void i18next.use(initReactI18next).init({
    resources: { ar: { translation: ar }, en: { translation: en } },
    lng: lang,
    fallbackLng: false,
    interpolation: { escapeValue: false }, // React escapes text; no HTML is ever injected (ADR-005 v1.1)
    returnNull: false,
  });
  // {{count, num}} in plural texts: digits follow the UI language (D-11), as the prototype's pl().
  i18next.services.formatter?.add('num', (value: unknown, lng: string | undefined) =>
    typeof value === 'number' ? formatNumber(value, lng === 'en' ? 'en' : 'ar') : String(value));
  return i18next;
}

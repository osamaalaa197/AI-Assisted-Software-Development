// TC-064: category names follow the UI language; dates DD/MM/YYYY and times in Riyadh; digits follow the UI
// language, asset numbers/coordinates Latin; Arabic plurals for 0, 1, 2, 3, 11, 100; mixed user text isolated.
import { screen } from '@testing-library/react';
import { beforeAll, describe, expect, it } from 'vitest';
import { categoryName, formatCoordinates, formatDate, formatDistance, formatNumber, formatTime } from '../../shared/lib/format';
import { initI18n } from '../../shared/lib/i18n';
import { renderRoute } from './render';

describe('TC-064 formatting', () => {
  let i18n: ReturnType<typeof initI18n>;
  beforeAll(() => { i18n = initI18n('ar'); });

  it.each([
    [0, 'لا توجد نتائج'],
    [1, 'نتيجة واحدة'],
    [2, 'نتيجتان'],
    [3, '٣ نتائج'],
    [11, '١١ نتيجة'],
    [100, '١٠٠ نتيجة'],
  ])('TC064_Arabic_plural_for_%i', (count, expected) => {
    expect(i18n.t('results', { count, lng: 'ar' })).toBe(expected);
  });

  it('TC064_English_plural_and_Western_digits', () => {
    expect(i18n.t('results', { count: 1, lng: 'en' })).toBe('1 result');
    expect(i18n.t('results', { count: 1000, lng: 'en' })).toBe('1,000 results');
  });

  it('TC064_dates_are_DD_MM_YYYY_of_the_Riyadh_day', () => {
    // 22:30 UTC on 16 Dec is 01:30 on 17 Dec in Riyadh (UTC+3): the Riyadh day is shown, whatever the browser zone.
    const instant = '2026-12-16T22:30:00Z';
    expect(formatDate(instant, 'ar')).toBe('١٧/١٢/٢٠٢٦');
    expect(formatDate(instant, 'en')).toBe('17/12/2026');
  });

  it('TC064_times_are_Riyadh_time_with_UI_digits', () => {
    expect(formatTime('2026-12-16T22:30:00Z', 'ar')).toBe('٠١:٣٠');
    expect(formatTime('2026-12-16T22:30:00Z', 'en')).toBe('01:30');
  });

  it('TC064_counts_and_distances_follow_the_UI_language', () => {
    expect(formatNumber(1234, 'ar')).toBe('١٬٢٣٤');
    expect(formatNumber(1234, 'en')).toBe('1,234');
    expect(formatDistance(3.24, 'ar')).toBe('٣٫٢');
    expect(formatDistance(3, 'en')).toBe('3.0');
  });

  it('TC064_asset_numbers_and_coordinates_stay_Latin_in_Arabic', () => {
    expect(formatCoordinates(24.7136, 46.6753)).toBe('24.713600, 46.675300');
    expect(i18n.t('saved', { n: 'AST-000123', lng: 'ar' })).toBe('تم حفظ الأصل AST-000123');
  });

  it('TC064_category_names_follow_the_UI_language', () => {
    const category = { nameAr: 'أعمدة الإنارة', nameEn: 'Street lights' };
    expect(categoryName(category, 'ar')).toBe('أعمدة الإنارة');
    expect(categoryName(category, 'en')).toBe('Street lights');
  });

  it('TC064_user_text_is_isolated_in_bdi', async () => {
    renderRoute('/', 'en');
    const name = await screen.findByText('خالد العتيبي');
    expect(name.tagName).toBe('BDI');
  });
});

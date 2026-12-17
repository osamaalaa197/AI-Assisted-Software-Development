// shared/api: antiforgery header on writes, ProblemDetails → message key for every code, network error → Retry.
// The message map is the shared "Errors" rule of task-specs (ui-spec §6); the Retry state is NFR-12 (TC-080 owns
// the full check in T-17 — this is its part for the shell).
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { ApiError, NetworkError, apiFetch } from '../../shared/api/client';
import { BY_STATUS, errorKey } from '../../shared/api/errors';
import { initI18n } from '../../shared/lib/i18n';
import en from '../../shared/lib/i18n/en.json';
import { ErrorState } from '../../shared/ui/ErrorState';

const contract = readFileSync(join(__dirname, '../../../../docs/03-engineering/api-contract.md'), 'utf8');
const codes = [...contract.slice(contract.indexOf('## Errors'), contract.indexOf('## Conventions')).matchAll(/^\| `([A-Z_]+)`(?:, `([A-Z_]+)`)?(?:, `([A-Z_]+)`)?/gm)]
  .flatMap((m) => m.slice(1).filter(Boolean)) as string[];

const at = (obj: object, key: string) => key.split('.').reduce<unknown>((o, k) => (o as Record<string, unknown>)?.[k], obj);

describe('shared/api', () => {
  beforeAll(() => initI18n('en'));
  afterEach(() => {
    vi.unstubAllGlobals();
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT';
  });

  it('TC063_every_api_error_code_maps_to_a_message', () => {
    expect(codes.length).toBeGreaterThanOrEqual(15);
    // MAX_LENGTH has messages only per field (ui-spec §6: name, notes) — no general row exists.
    const fieldOf: Record<string, string> = { MAX_LENGTH: 'name' };
    for (const code of codes.filter((c) => !(c in BY_STATUS))) {
      const key = errorKey(new ApiError(400, { code }), fieldOf[code]);
      expect(key, code).not.toBe('errors.http500');
      expect(typeof at(en, key), `${code} → ${key}`).toBe('string');
    }
  });

  it('TC063_status_codes_of_api_contract_v1_4_map_to_the_message_of_their_status', () => {
    // T-04 Q1 (D-46): every one of them is in the contract, and the contract has no other status-only code.
    expect(Object.keys(BY_STATUS).sort()).toEqual(
      ['ANTIFORGERY_INVALID', 'FORBIDDEN', 'INTERNAL_ERROR', 'TOO_MANY_ATTEMPTS', 'UNAUTHENTICATED'],
    );
    for (const [code, { status }] of Object.entries(BY_STATUS)) {
      expect(codes, code).toContain(code);
      const key = errorKey(new ApiError(status, { code }));
      expect(key, code).toBe(code === 'TOO_MANY_ATTEMPTS' ? 'errors.http429' : 'errors.http500');
      expect(typeof at(en, key), `${code} → ${key}`).toBe('string');
    }
  });

  it('TC063_status_and_network_errors_map_to_their_messages', () => {
    expect(errorKey(new ApiError(413, null))).toBe('errors.http413');
    expect(errorKey(new ApiError(429, null))).toBe('errors.http429');
    expect(errorKey(new ApiError(500, null))).toBe('errors.http500');
    expect(errorKey(new NetworkError(new TypeError('Failed to fetch')))).toBe('errors.network');
    expect(errorKey(new ApiError(400, { code: 'MAX_LENGTH' }), 'notes')).toBe('errors.MAX_LENGTH.notes');
    expect(errorKey(new ApiError(400, { code: 'INVALID_VALUE' }), 'from')).toBe('errors.INVALID_VALUE.dateRange');
    expect(errorKey(new ApiError(400, { code: 'INVALID_VALUE' }))).toBe('errors.INVALID_VALUE.general');
  });

  it('TC063_writes_send_the_antiforgery_header_and_reads_do_not', async () => {
    document.cookie = 'XSRF-TOKEN=abc%2B1';
    const fetchMock = vi.fn(async () => new Response(null, { status: 204 }));
    vi.stubGlobal('fetch', fetchMock);
    await apiFetch('/api/health', { method: 'POST' });
    await apiFetch('/api/health');
    const calls = fetchMock.mock.calls as unknown as [string, RequestInit][];
    expect(new Headers(calls[0]![1].headers).get('X-XSRF-TOKEN')).toBe('abc+1');
    expect(new Headers(calls[1]![1].headers).get('X-XSRF-TOKEN')).toBeNull();
    expect(calls[0]![1].credentials).toBe('same-origin');
  });

  it('TC063_problem_details_and_network_failures_become_typed_errors', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify({ status: 409, code: 'CONFLICT' }), { status: 409, headers: { 'Content-Type': 'application/problem+json' } })));
    await expect(apiFetch('/api/health')).rejects.toMatchObject({ status: 409, problem: { code: 'CONFLICT' } });
    vi.stubGlobal('fetch', vi.fn(async () => { throw new TypeError('Failed to fetch'); }));
    await expect(apiFetch('/api/health')).rejects.toBeInstanceOf(NetworkError);
  });

  it('TC080_part_error_state_shows_the_network_message_and_retries', async () => {
    const retry = vi.fn();
    render(<ErrorState error={new NetworkError(null)} onRetry={retry} />);
    expect(screen.getByRole('alert')).toHaveTextContent(en.errors.network);
    await userEvent.click(screen.getByRole('button', { name: en.errors.retry }));
    expect(retry).toHaveBeenCalledOnce();
  });
});

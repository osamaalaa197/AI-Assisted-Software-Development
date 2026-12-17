// Return URL after sign-in (TC-005, ADR-007 RV-SEC-21): only a same-origin relative path is followed; anything
// else — absolute or protocol-relative URLs, backslashes, control characters, the sign-in page itself — gives "/".

/** Sign-in path that brings the user back to `path` (path + query + hash of this app) afterwards. */
export function signInPath(path: string): string {
  return path === '/' ? '/login' : `/login?returnUrl=${encodeURIComponent(path)}`;
}

export function safeReturnUrl(raw: string | null | undefined): string {
  if (!raw || !raw.startsWith('/') || raw.startsWith('//')) return '/';
  // Browsers read "\" as "/" ("/\evil" = "//evil"); control characters are dropped from URLs before parsing.
  if ([...raw].some((c) => c === '\\' || c.charCodeAt(0) < 0x20 || c.charCodeAt(0) === 0x7f)) return '/';
  const origin = window.location.origin;
  let url: URL;
  try {
    url = new URL(raw, origin);
  } catch {
    return '/';
  }
  if (url.origin !== origin || url.pathname === '/login') return '/';
  return url.pathname + url.search + url.hash;
}

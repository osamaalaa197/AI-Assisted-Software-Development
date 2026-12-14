# Sitemap & Navigation
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Recorded at G2 on 2026-12-11 (D-16, not relied on — D-37; G2 approval requested); content unchanged since approval; version header added 2026-12-12 |

```mermaid
flowchart TD
  LOGIN[SCR-01 Sign in] --> DASH[SCR-02 Dashboard]
  DASH --- NAV{{Main navigation}}
  NAV --> DASH
  NAV --> MAP[SCR-03 Assets — Map view]
  NAV --> LIST[SCR-04 Assets — List view]
  MAP <-->|toggle, same filters| LIST
  MAP --> DET[SCR-05 Asset details]
  LIST --> DET
  NAV -->|Admin| NEW[SCR-06 Asset form — add / edit]
  DET -->|Admin: Edit| NEW
  DET -->|Admin: Delete| DEL[SCR-07 Delete confirmation dialog]
  NEW --> PROX[SCR-08 Proximity warning panel]
  NAV -->|Admin| CAT[SCR-09 Categories]
  NAV -->|Admin| USR[SCR-10 Users]
  USR --> USRF[SCR-11 User form dialog]
  NAV --> LANG[Language toggle AR/EN]
  NAV --> OUT[Sign out]
```

| Menu item | Admin | Viewer | Why |
|---|---|---|---|
| Dashboard (home) | ✓ | ✓ | Q32: both roles see indicators; it's the natural landing page |
| Assets (map / list) | ✓ | ✓ | Core browsing; map and list are two views of one result set (Q40) |
| + Add asset | ✓ | — | FR-02: hidden, not disabled, for Viewers (cleaner UI) |
| Categories | ✓ | — | Q10 |
| Users | ✓ | — | Q44 |
| AR / EN | ✓ | ✓ | Q60 |

Navigation pattern: **top bar on desktop, bottom tab bar on mobile** (thumb reach for field use by P-01). Max depth 2 clicks to any task (NFR-10).

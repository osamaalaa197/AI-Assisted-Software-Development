# ADR-010 — Photo storage
**Status:** Proposed for G3 · **Drivers:** FR-13, NFR-05, NFR-09

## Options
| Option | For | Against |
|---|---|---|
| **A. Files on a mounted volume, path in the asset row; served by an authorised endpoint** | Simple; DB stays small; backup = copy folder | Two things to back up (DB + folder) |
| B. `bytea` in PostgreSQL | One backup | DB grows with images; slower queries/backups |
| C. Object storage (S3/Azure Blob) | Scales | External service/cost; not needed (Q52, Q71) |

## Decision
**A.** On upload: check size ≤ 5 MB, read the file signature (JPEG/PNG only, not the file name), store under a generated name (`{assetId}/{guid}.jpg|png`), create a small thumbnail for lists and popups. Only signed-in users can fetch photos.

## Consequences
+ Easy backup script (NFR-09). − If hosting later moves to cloud, the storage class can be swapped behind one interface.

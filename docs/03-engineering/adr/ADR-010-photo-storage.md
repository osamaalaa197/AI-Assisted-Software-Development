# ADR-010 — Photo storage
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Drivers:** FR-13, NFR-05, NFR-09 · **Date:** 2026-12-11

## Context
One optional photo per asset, JPG/PNG, ≤ 5 MB (FR-13, Q5); uploads must be checked by real file type (NFR-05); photos must be included in backup (NFR-09); photos are visible only to signed-in users.

## Options
| Option | For | Against |
|---|---|---|
| **A. Files on a mounted volume, path in the asset row; served by an authorised endpoint** | Simple; DB stays small; backup = copy folder | Two things to back up (DB + folder) |
| B. `bytea` in PostgreSQL | One backup | DB grows with images; slower queries/backups |
| C. Object storage (S3/Azure Blob) | Scales | External service/cost; not needed (Q52, Q71) |

## Decision
**A.** On upload: check size ≤ 5 MB (request limit 6 MB), decode the image (JPEG/PNG only, by content not by name; ≤ 8000 px per side, ≤ 40 MP), **re-encode it with SkiaSharp so all metadata (EXIF, GPS) is removed**, store under a generated name (`{assetId}/{guid}.jpg|png`) behind `IPhotoStore`, create a small thumbnail for lists and popups. Only signed-in users can fetch photos; photos of archived assets return 404 (v1.1).

## Consequences
+ Easy backup script (NFR-09). − If hosting later moves to cloud, the storage class can be swapped behind one interface.

## Verification
How this decision is proven in practice: TC-029, TC-030 (type by signature, size), TC-034, TC-066 (authorised access), TC-069 (backup/restore includes photos); review-04 SEC-12, SEC-13.

## Changes after independent review (v1.1 · 2026-12-12)
| Finding | Control added | Test |
|---|---|---|
| RV-SEC-07 upload hardening, RV-SEC-08 EXIF | **Decode and re-encode every upload** (JPEG → JPEG q85, PNG → PNG) after honouring the EXIF orientation. Re-encoding strips all metadata (GPS, device, timestamps) and defeats polyglot files; a file that does not decode is refused (`PHOTO_TYPE`). Before decoding, the header dimensions are read and images above 8,000 px per side or 40 MP are refused (`PHOTO_DIMENSIONS`) to stop decompression bombs. Request size limit 6 MB on the upload endpoints (Kestrel + multipart limits). | TC-029, TC-030, TC-075 |
| RV-SEC-07 serving | Photo endpoints send `Content-Type` from the stored type, `X-Content-Type-Options: nosniff`, `Content-Disposition: inline; filename="<asset-number>.jpg"`, `Cache-Control: private, max-age=300`. | TC-067 |
| RV-SEC-06 archived photos | `GET /assets/{id}/photo`, `/thumbnail`, `PUT` and `DELETE` return **404** for archived assets; files of archived assets are kept only for backup. | TC-048 |
| RV-SEC-14 licence | Image library: **SkiaSharp (MIT)**. ImageSharp was considered and **rejected**: its Six Labors Split License can require a paid licence, which needs BO approval (Q71). Every dependency is listed in the licence inventory (T-35). | TC-079 |

**Feature:** FEAT-07 — Map location picker & KSA validation · **Priority:** M · **Release:** v0.3
**Requirements:** FR-21, FR-22 ([SRS](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/01-business-analysis/SRS.md)) · **User stories:** US-04
**Why it exists:** BR-02: accurate locations inside Saudi Arabia (Q21, C-08)
**Screens:** SCR-06 ([screen specs](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/02-product-design/screen-specs.md))
**Test cases:** TC-036, TC-037, TC-038, TC-039 ([test cases](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/05-qa/test-cases.md))

## Tasks
- [ ] T-03: Persistence foundation: DbContext, provider selection by config, migrations (extensions, sequence), KSA boundary load, seed categories, Data Protection keys in DB (search: `T-03:` in issues)
- [ ] T-13: Domain: Asset, AssetNumber, AssetStatus, GeoPoint, text limits; Create/Edit use cases; ports `ISpatialService`, `IAssetNumberGenerator` (search: `T-13:` in issues)
- [ ] T-14: Persistence: asset repository, number sequence, `IsInsideKsa` (PostGIS), search_text maintenance (search: `T-14:` in issues)
- [ ] T-18: Map picker: tap/drag marker, GPS button, KSA feedback; E2E registration (search: `T-18:` in issues)

_Generated from the approved plan v2.0 (implementation-plan.md)._

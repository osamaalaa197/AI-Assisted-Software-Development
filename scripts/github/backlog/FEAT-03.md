**Feature:** FEAT-03 — Asset registration & editing · **Priority:** M · **Release:** v0.3
**Requirements:** FR-09 – FR-13, FR-16, FR-20 ([SRS](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/01-business-analysis/SRS.md)) · **User stories:** US-04, US-06, US-09
**Why it exists:** BR-01, BR-03: core inventory and condition tracking
**Screens:** SCR-06 ([screen specs](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/02-product-design/screen-specs.md))
**Test cases:** TC-026, TC-027, TC-028, TC-029, TC-030, TC-031, TC-032, TC-033, TC-034, TC-035 ([test cases](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/05-qa/test-cases.md))

## Tasks
- [ ] T-13: Domain: Asset, AssetNumber, AssetStatus, GeoPoint, text limits; Create/Edit use cases; ports `ISpatialService`, `IAssetNumberGenerator` (search: `T-13:` in issues)
- [ ] T-14: Persistence: asset repository, number sequence, `IsInsideKsa` (PostGIS), search_text maintenance (search: `T-14:` in issues)
- [ ] T-15: Photos: `IPhotoStore` (file system), signature + size check, thumbnail, authorised download (search: `T-15:` in issues)
- [ ] T-16: Assets API: create, edit (number/date ignored), photo replace/remove (search: `T-16:` in issues)
- [ ] T-17: Asset form UI: fields, counters, status tiles, photo picker + camera, validation messages (search: `T-17:` in issues)

_Generated from the approved plan v2.0 (implementation-plan.md)._

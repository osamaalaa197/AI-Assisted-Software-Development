# Boundary sources (ADR-008 v3.1, task-specs T-02)

Downloaded once on 2026-12-16 by the T-02 agent; **CI never downloads**. Files are kept byte for byte (`.gitattributes`: `-text`).

## Primary — the boundary that is loaded
| File | What | SHA-256 |
|---|---|---|
| `osm-307584.overpassql` | The pinned Overpass query, unchanged | `690e3d942a414fc72607e3e6c72401ede4a7c58c4da7eaca79407d57bce61a85` |
| `osm-307584.json` | Result of that query from `https://overpass-api.de/api/interpreter`, saved unchanged. Relation 307584 version 174, 2026-11-11T18:36:33Z; OSM base 2026-12-16T20:42:50Z | `177b990c93f9cf3785f386d3e06e32ee85208783d72a230057409a29628d3d20` |
| `ksa-boundary.geojson` | Built by `scripts/data/build-boundary.py` (shapely `polygonize` over all `outer`/`inner` ways, maritime ways included) | `63dd4ab6bb45adbdbe7c2bc766219a328b62af86d37db335f374d58e62d0407a` |
| `boundary-source.json` | The `boundary_source` row written by the build | — |

Licence: ODbL 1.0 — © OpenStreetMap contributors (https://www.openstreetmap.org/copyright).

## Second source — for the TC-085 check only (never loaded)
geoBoundaries gbOpen ADM0, full resolution (not `_simplified`, task-specs T-02 Q8), repository `wmgeolab/geoBoundaries` at commit **`8ce2700661a28ee944350e2b329bbabb58d2ff83`**, path `releaseData/gbOpen/<ISO>/ADM0/`, downloaded through `media.githubusercontent.com` (Git LFS). Licence and underlying source as stated in each file's metadata.

| ISO | Country | Licence (metadata) | Underlying source (metadata) | SHA-256 of `.geojson` | SHA-256 of `-metaData.json` |
|---|---|---|---|---|---|
| SAU | Saudi Arabia | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `665890080c978f7acdf4b10b814436cc305a5c37d5c7ad406856714a9a3843c5` | `dc12be0efb2c2dd4329bf3cc2269330c9669254877cc99bf295d7e100ab7df89` |
| JOR | Jordan | Creative Commons Attribution 4.0 International (CC BY 4.0) | geoBoundaries, Wikipedia | `9234e16ba454e5f5ffc43d34a5941c2f98c7727f2d559c4195006f7d86b72c7d` | `ce9c6342ae2eaf48055d0f761387b151be4d59fedb41f403007eb8c9ac8c24f1` |
| IRQ | Iraq | Public Domain | Natural Earth | `fd6bea9e566a234d85ff59efd9cb17e411df7ea5dd469923a1461d6cd975fd0c` | `db9ebf68cddb294fd67b50688ed96e6a9f8a5d2ee40c4d64b0073a3153552574` |
| KWT | Kuwait | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `ee9a6ab896afa735109d5bde836abfbde79c3413a358d4a2a62392dec929e100` | `a6f0d71b4d41b88f3e524d643410485aaa3e656df3d3012079533533e3b6d86b` |
| BHR | Bahrain | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `cc75e86fb0075be1635a7e46b502ce055b023a9c05fb71715704e5a8ec123d28` | `a325f2f6572693012ab52d87280828593f27e0f012597ca2487fc1d2bdfbe92e` |
| QAT | Qatar | Open Data Commons Open Database License 1.0 | Open Street Map, Wambacher (https//wambachers-osm.website/boundaries/) | `2a14d3068d2fc131ed411d9db187a1579f6d207d4c577bd453920213b8193ee9` | `22638e7bdd2df2bb93b52ca15be5db236b6953824a2412b03734bb504a2b508f` |
| ARE | United Arab Emirates | Public Domain | geoBoundaries, Wikipedia | `fd01cfc50d37a939a22f1c3bd6fd7a47bc96f14a01256ccd626a823839c8cf79` | `0732954e88cd4f55fbace65820dafc3fb163dff3b1abb2e526878b7942ecea6c` |
| OMN | Oman | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `b0a867aca1ebfe9428f32bca63417d726683fd87249f998466b369f2a83ef4f2` | `091eb2c2214cd9dcd7bd34bcae0e233584f6691acc97687564b019ef6b89b4b4` |
| YEM | Yemen | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `ff843c793c76687c99392196a85a0b066321fcf1a75f8b2565c3449942a86f4f` | `97be4f0bf83c13c569940000c1ec2cb9a8a6b02b1b20270ee3e6502d3aae3020` |
| EGY | Egypt | Open Data Commons Open Database License 1.0 | OpenStreetMap, Wambacher | `ff68e5e1d78b1e18a2b5e43b4cfde69231da56b556c602e4ee04568db63b1b61` | `dba7b969590cb9ec17f2ad863569b81d7ee905d89429194de36c5be7fa6dc664` |

**Note on independence:** the geoBoundaries files for Saudi Arabia, Bahrain, Egypt, Kuwait, Oman, Qatar and Yemen are themselves derived from OpenStreetMap (Wambacher extract, 2023, land only). Jordan and the UAE come from geoBoundaries/Wikipedia, and Iraq from Natural Earth (generalised). The check is therefore an agreement check against an earlier, land-only OSM extract plus three coarser files, not against a fully independent survey (reported to the AI Lead in T-02 part 3).

## Second-source differences recorded in the TC-085 trial run (D-44, D-45)
ADR-008 v3.1: a difference that comes only from the second source is recorded, not treated as a source fault. The listed rule for that border is checked with fixed control points instead; the measured value stays in `check-result.json` and `boundary_source.notes` as information. Data: `check-exceptions.json` — status: **APPROVED — AI Lead, 2026-12-17 (D-45): 15 control points**.

| Border | Rule replaced | Why (from the trial run) | BO acceptance needed |
|---|---|---|---|
| EGY | (c) | Tiran and Sanafir: geoBoundaries EGY (OSM extract 2023) still assigns the islands to Egypt | No (listed in ADR-008 v3.1) |
| JOR | (a) | geoBoundaries JOR comes from Wikipedia and is coarse (up to 3.2 km off near 29.82, 36.76) | No (listed in ADR-008 v3.1) |
| YEM | (a) | coarse desert/mountain border in geoBoundaries (up to 2.0 km off near 17.17, 43.15) | No (listed in ADR-008 v3.1) |
| IRQ | (c) | geoBoundaries IRQ comes from Natural Earth (generalised): 1,368 km² up to 5.9 km from the border near 30.61, 42.59 | **Yes — new (Q77)** |
| ARE | (c) | geoBoundaries ARE comes from Wikipedia and is coarse near Khor al Udeid (0.65 km² up to 1.8 km near 24.27, 51.58) | No (listed in ADR-008 v3.1) |

**Control points** (asserted against the pinned boundary). Provenance: GeoNames gazetteer (geonames.org, CC BY 4.0), country dumps SA.zip, AE.zip, EG.zip downloaded 2026-12-17; each point carries its record id.

| Border | Place | lat, lng | Expected | Source record |
|---|---|---|---|---|
| JOR | Haql | 29.28627, 34.94687 | inside | GeoNames 106102 (SA.zip) |
| JOR | Al Haditha border post (Manfadh al Hadithah) | 31.51482, 37.11385 | inside | GeoNames 12603555 (SA.zip) |
| JOR | Tabuk | 28.3998, 36.57151 | inside | GeoNames 101628 (SA.zip) |
| IRQ | Arar | 30.97531, 41.03808 | inside | GeoNames 108512 (SA.zip) |
| IRQ | Rafha | 29.63425, 43.51941 | inside | GeoNames 103012 (SA.zip) |
| IRQ | Markaz al Mahafir (border-guard post) | 30.77664, 42.54366 | inside | GeoNames 393023 (SA.zip) |
| YEM | Sharurah | 17.49083, 47.11262 | inside | GeoNames 8019123 (SA.zip) |
| YEM | Al Wadiah | 17.05838, 47.08902 | inside | GeoNames 108753 (SA.zip) |
| YEM | Najran | 17.49326, 44.12766 | inside | GeoNames 103630 (SA.zip) |
| YEM | Al Kharkhayr (border settlement) | 18.85984, 51.12801 | inside | GeoNames 11498509 (SA.zip) |
| ARE | Al Batha (Markaz Batha') | 24.11969, 51.5802 | inside | GeoNames 398923 (SA.zip) |
| ARE | Al Ghuwaifat (UAE border post) | 24.1454, 51.64174 | outside | GeoNames 12749680 (AE.zip) |
| EGY | Tiran island | 27.94892, 34.55132 | inside | GeoNames 347268 (SA.zip) |
| EGY | Tiran island (record filed under Egypt) | 28.00596, 34.51244 | inside | GeoNames 12747086 (EG.zip) |
| EGY | Sanafir island | 27.93361, 34.70806 | inside | GeoNames 349660 (SA.zip) |

**Near-border substitutions (D-45, for BO acceptance with Q77):**
- **IRQ — Markaz al Mahafir (GeoNames SA 393023):** GeoNames has no crossing-post record for Jadidat Arar (the town record Al Judayyidah, SA 105274, is 4.4 km from the boundary); Markaz al Mahafir is the nearest reliable near-border record (border-guard post, 1.0 km), on the stretch where the second source differs most.
- **YEM — Al Kharkhayr (GeoNames SA 11498509):** GeoNames has no crossing-post record for Al Wadiah within 2 km of the boundary (all Al Wadiah records are 9–13 km away); Al Kharkhayr is the nearest reliable near-border record (settlement, 1.2 km). It lies in the eastern desert sector, where the sources agree. The western mountain sector is excluded because the sources disagree there (GeoNames country codes and the OSM line differ by up to about 1.5 km) — a known limitation, not a source fault.

**Limitation:** Control points are border-guard-post and settlement anchors, not official crossing coordinates. An official crossing coordinate would need a Saudi customs publication (future improvement).

## Rebuild
```
python -m pip install --require-hashes -r scripts/data/requirements.txt
python scripts/data/build-boundary.py     # writes ksa-boundary.geojson + boundary-source.json
python scripts/data/check-boundary.py     # TC-085 (uses check-exceptions.json), writes check-result.json
```

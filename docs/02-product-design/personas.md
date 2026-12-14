# Personas
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Recorded at G2 on 2026-12-11 (D-16, not relied on — D-37; G2 approval requested); content unchanged since approval; version header added 2026-12-12 |
Derived from the two BRD actors and the BO answers. Used to justify design choices (the "why" column in the UI spec).

## P-01 Khalid — System Admin (مدير النظام)
| | |
|---|---|
| Role | Asset inventory supervisor at the municipality utilities department |
| Goals | Register field assets accurately, keep status current, avoid duplicates, manage staff accounts |
| Context | 60% office desktop, 40% in the field on a phone while standing next to the asset |
| Language | Arabic first; reads English labels |
| Tech comfort | Medium; uses web apps daily, not a GIS expert |
| Pain points | Duplicate records from different teams; hard-to-read maps on small screens; slow forms |
| Design implications | Mobile-first asset form; tap-to-place map with GPS button; duplicate warning must be obvious but not blocking (Q30); large tap targets |

## P-02 Noura — Viewer (مستخدم الاستعراض)
| | |
|---|---|
| Role | Planning / maintenance coordinator who consumes the inventory |
| Goals | Find assets quickly, see where problems are (needs maintenance / out of service), check counts |
| Context | Mostly desktop; sometimes phone in meetings |
| Language | Arabic or English (switches) |
| Tech comfort | Medium |
| Pain points | Can't find an asset when the name is typed with different Arabic letters (أ/ا, ة/ه) |
| Design implications | Search box always visible; Arabic-insensitive search (FR-28); map + list share filters; read-only UI with no disabled clutter |

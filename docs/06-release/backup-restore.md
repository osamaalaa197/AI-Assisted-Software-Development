# GeoAssets backup and restore guide

T-16 · NFR-09 · TC-069

## What is backed up

Each backup is written to `backups/YYYY-MM-DD_HH-mm-ss_UTC/` and contains:

- `database.dump` — PostgreSQL custom-format archive (`pg_dump -Fc`)
- `photos.tar` — the complete `photos` volume, including original images and thumbnails
- `manifest.txt` — non-secret row counts and, for the T-16 check, the id and SHA-256 of one photo fetched from the app

The Data Protection certificate is **not** included. Keep it with the other environment secrets, outside the backup. If it is unavailable during restore, use a new certificate: the old key ring cannot be unprotected, existing sessions are invalidated, and users must sign in again. No application data is lost.

Backups may contain sensitive application data. The local `backups/` directory is git-ignored; store production backups using the organisation's approved protected storage and retention procedure.

## T-16 source check

Prerequisites: Docker Compose, Git Bash, Python 3, and a configured `.env` with the first administrator credentials. The scripts do not print credentials. They make only loopback API requests and local Docker/database operations; they do not call external services.

Run from the repository root:

```bash
bash scripts/ops/seed-for-backup-check
bash scripts/ops/backup geoassets-t16
```

The seed script creates an isolated project (`geoassets-t16`) with its own project-scoped volumes. It uses the configured first administrator through the local API to create 2 categories, 20 unique active assets inside the boundary, and 3 photos. It does not depend on the T-13 demo seeder or on a specific record id. It records the before counts and the SHA-256 of one app-served photo.

The backup script verifies that `pg_restore --list` reads the dump and lists the `users`, `categories` and `assets` tables. Every photo-bearing asset has an original and a derived thumbnail: 3 photo-bearing assets therefore correspond to 6 physical image files in `photos.tar`. The script checks the archive's regular-file count against the database-derived physical-file count. The Data Protection certificate is not copied.

CI runs this same seeded-source and backup check in a disposable `geoassets-t16` Compose project with a 10-minute job timeout, then uploads the verified backup as a workflow artifact. The CI runner tears down that project's containers and volumes after the check.

## Restore

`scripts/ops/restore <backup-folder>` restores the database dump and photo-volume tar into the empty `geoassets-t16-restore` project. It refuses a target database containing user objects (while allowing objects installed by PostgreSQL extensions such as PostGIS), verifies the archive and manifest before restoring, then replaces matching archive objects before checking the restored row counts, app-served photo SHA-256, and administrator login. It generates a fresh Data Protection certificate outside the backup folder; the certificate and password are not uploaded as evidence.

The `backup-restore-check` CI job runs the restore with a 10-minute job timeout. It creates isolated `geoassets-t16` and `geoassets-t16-restore` Compose projects, each with its own project-prefixed `db-data` and `photos` volumes. Since both publish host ports 5432 and 8443, the source containers are stopped without deleting their volumes before the restore project starts. The job first verifies that restore rejects a deliberately non-empty target, then restores to the empty target. At the end, CI removes both projects and all their volumes.

The `t16-part2-restore-evidence` workflow artifact contains a non-secret `restore-evidence.txt` and `sample-photo.jpg`; it does not contain database credentials, the Data Protection certificate, or the certificate password. Review this artifact for the one-time check below.

## AI Lead's one-time restored-data check

- [x] Confirm `restore-evidence.txt` reports matching `before_*` and `after_*` counts for users, categories, assets and photo-bearing assets.
- [x] Open `sample-photo.jpg` from the artifact and confirm the restored photo is viewable; compare its recorded source and restored SHA-256 values.
- [x] Confirm `admin_login=passed` in the evidence; the restore script signs in to the restored app using the configured administrator without logging credentials.

Result: **Pass**, reported by the AI Lead on 2026-12-21. See the [TC-069 result](../05-qa/results/v0.1.csv) and [reported evidence note](../05-qa/results/evidence/TC-069-2026-12-21.md).

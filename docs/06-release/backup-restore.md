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

Part 2 of T-16 adds the restore procedure and records the restore evidence here. Restore must target an empty database and a separate Compose project. The source containers are stopped (without deleting their volumes) before the restore project starts because both Compose projects publish host ports 5432 and 8443. The restore project uses its own volumes and a freshly generated Data Protection certificate.

## AI Lead's one-time restored-data check

- [ ] Open the restored app and sign in with the configured administrator credentials.
- [ ] Confirm the asset list shows the same active asset count as the before-state.
- [ ] Open one asset with a photo and confirm the photo is visible.
- [ ] Confirm the restore evidence records matching before/after counts for users, categories, assets and photo-bearing assets, and the same SHA-256 for the sample photo endpoint.

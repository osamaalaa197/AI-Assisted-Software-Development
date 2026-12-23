# T-17 Part 3 — hand-over pack for the two manual checks

For the AI Lead. TC-071 and TC-072 stay **NotRun** in `docs/05-qa/results/v0.1.csv` until you report each result; the row is then written with `by = AI Lead (reported)` and the evidence file name. The AI does not mark either as passed.

## TC-072 — Safari on a real iPhone (sign-in, register with photo and location, search, map)

Chrome, Edge and Firefox are covered by the `regression` CI job; this is the Safari (iOS) half. Limitation to state in the note: on Firefox the CI leg ignores TLS errors on the loopback stack (TLS is verified on Chrome and Edge, not on Firefox).

**Route (local HTTPS certificate, mkcert):**
1. On the computer: `bash scripts/dev/setup` — adds this computer's LAN IP to the certificate (it lists `localhost`, `geoassets.test` and the LAN IP).
2. `docker compose up --build` (run by you on your machine, not by the AI).
3. Allow inbound TCP **8443** in the computer firewall (private network only).
4. Find the CA file: `mkcert -CAROOT` → copy **`rootCA.pem` only** to the iPhone (AirDrop / e-mail to yourself). **Never share `rootCA-key.pem`.**
5. iPhone: open the file → *Profile Downloaded* → Settings → *Profile Downloaded* → Install.
6. iPhone: Settings → General → About → *Certificate Trust Settings* → switch **on** full trust for the mkcert root.
7. iPhone and computer on the same Wi-Fi. Safari → `https://<LAN IP>:8443`. The padlock must show no warning.
8. When finished: remove the profile (Settings → General → VPN & Device Management) and close the firewall port.

**Checklist (Safari, iPhone, portrait):**
- [ ] A. Sign in with the admin account → dashboard opens.
- [ ] B. Register an asset: name, category, status; **choose a photo** (camera roll); **place the marker** by tapping the map; Save → details open with the photo.
- [ ] C. Assets list → search for the new asset's name → it is found.
- [ ] D. Map → the new asset's marker is shown; tap it → popup with a link to details.
- [ ] E. Optional: switch the language to Arabic and repeat step C (RTL).

**Evidence to bring:** one screenshot per step A–D (sign-in/dashboard, saved details with photo, search result, map with marker); optional 1-minute screen recording; iOS version (Settings → General → About), the commit you ran (`git rev-parse HEAD`), date, and any step that failed (with a screenshot). Save as `docs/05-qa/results/evidence/TC-072-<date>.md` listing the files.

## TC-071 — keyboard only (desktop, one browser; say which)

Record a **2–3 minute screen video** with the keyboard only (no mouse), covering:
- [ ] 1. Register an asset end to end: Tab through the form, **choose the photo** (Enter on the photo button), **place the marker with Enter** on the map, Save.
- [ ] 2. Mobile width (window 390 px or DevTools device mode): open the **filter sheet**; focus stays inside it; **Esc** closes it and focus returns to the button that opened it.
- [ ] 3. In a dialog (e.g. Delete asset or Add user): **Enter** runs the main action; Esc/Cancel closes it and focus returns to where it was.
- [ ] 4. Paging in the list: after changing the page, focus does not fall to the page body.
- [ ] 5. In a **date filter**, Tab and Shift+Tab out of it: focus never falls to the page.
- [ ] 6. **Remove photo** on the form: focus moves to *Choose photo*.
- [ ] 7. Quick look: text contrast ≥ 4.5:1, control borders ≥ 3:1, touch targets ≥ 44 px at 390 px, no duplicate ids (axe already checks contrast and ids; note anything you see).

**Evidence:** the video file (or link), browser and version, commit, date, and for each of 1–6 pass/fail with the time stamp of any failure. Save as `docs/05-qa/results/evidence/TC-071-<date>.md`.

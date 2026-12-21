#!/usr/bin/env bash
set -euo pipefail

OPS_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OPS_PROJECT="${GEOASSETS_COMPOSE_PROJECT:-geoassets}"
OPS_API_BASE_URL="https://localhost:8443"
OPS_CURL_LOOPBACK=(--resolve localhost:8443:127.0.0.1)

ops_fail() {
  printf 'T-16: %s\n' "$*" >&2
  exit 1
}

ops_require_commands() {
  local command
  for command in docker curl tar awk grep find sha256sum base64 tr chmod mktemp seq date rm mv; do
    command -v "$command" >/dev/null 2>&1 || ops_fail "Required command not found: $command"
  done

  if command -v python3 >/dev/null 2>&1; then
    OPS_PYTHON=python3
  elif command -v python >/dev/null 2>&1; then
    OPS_PYTHON=python
  else
    ops_fail "Python 3 is required for safe JSON handling."
  fi
}

ops_compose() {
  if [[ -n "${OPS_COMPOSE_OVERRIDE:-}" ]]; then
    docker compose --project-directory "$OPS_ROOT" \
      -f "$OPS_ROOT/compose.yaml" -f "$OPS_COMPOSE_OVERRIDE" \
      -p "$OPS_PROJECT" "$@"
  else
    docker compose --project-directory "$OPS_ROOT" -p "$OPS_PROJECT" "$@"
  fi
}

ops_db_query() {
  local query="$1"
  ops_compose exec -T db sh -c \
    'exec psql -X -A -t -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$1"' \
    _ "$query"
}

ops_db_counts() {
  local query
  query="SELECT concat_ws('|',
    (SELECT count(*)::text FROM users),
    (SELECT count(*)::text FROM categories),
    (SELECT count(*)::text FROM assets),
    (SELECT count(*)::text FROM assets WHERE photo_path IS NOT NULL),
    (SELECT coalesce(min(id), 0)::text FROM assets WHERE photo_path IS NOT NULL AND NOT is_archived)
  );"
  ops_db_query "$query"
}

ops_api_login() {
  local temp_dir="$1"
  local username password login_json

  OPS_COOKIE_JAR="$temp_dir/cookies.txt"
  : > "$OPS_COOKIE_JAR"
  chmod 600 "$OPS_COOKIE_JAR"

  username="$(ops_compose exec -T app printenv GEOASSETS_ADMIN_USERNAME | tr -d '\r')"
  password="$(ops_compose exec -T app printenv GEOASSETS_ADMIN_PASSWORD | tr -d '\r')"
  if [[ -z "$username" || -z "$password" ]]; then
    ops_fail "The running app has no configured first-admin credentials."
  fi

  curl "${OPS_CURL_LOOPBACK[@]}" --insecure --silent --show-error --fail --max-time 30 \
    --cookie "$OPS_COOKIE_JAR" --cookie-jar "$OPS_COOKIE_JAR" \
    "$OPS_API_BASE_URL/api/auth/antiforgery" --output /dev/null

  login_json="$(
    OPS_LOGIN_USERNAME="$username" OPS_LOGIN_PASSWORD="$password" "$OPS_PYTHON" -c \
      'import json, os; print(json.dumps({"username": os.environ["OPS_LOGIN_USERNAME"], "password": os.environ["OPS_LOGIN_PASSWORD"]}))'
  )"
  unset username password

  printf '%s' "$login_json" | curl "${OPS_CURL_LOOPBACK[@]}" --insecure --silent --show-error --fail --max-time 30 \
    --cookie "$OPS_COOKIE_JAR" --cookie-jar "$OPS_COOKIE_JAR" \
    --header 'Origin: https://localhost:8443' \
    --header 'Content-Type: application/json' \
    --data-binary @- \
    "$OPS_API_BASE_URL/api/auth/login" --output /dev/null
  unset login_json

  OPS_XSRF_TOKEN="$(awk '$6 == "XSRF-TOKEN" { token = $7 } END { print token }' "$OPS_COOKIE_JAR")"
  [[ -n "$OPS_XSRF_TOKEN" ]] || ops_fail "Sign-in did not issue an antiforgery token."
}

ops_api_create_category() {
  local name_ar="$1" name_en="$2" response
  response="$(
    curl "${OPS_CURL_LOOPBACK[@]}" --insecure --silent --show-error --fail-with-body --max-time 30 \
      --cookie "$OPS_COOKIE_JAR" --cookie-jar "$OPS_COOKIE_JAR" \
      --header "X-XSRF-TOKEN: $OPS_XSRF_TOKEN" \
      --header 'Origin: https://localhost:8443' \
      --header 'Content-Type: application/json' \
      --data-binary "$("$OPS_PYTHON" -c 'import json,sys; print(json.dumps({"nameAr":sys.argv[1],"nameEn":sys.argv[2]}))' "$name_ar" "$name_en")" \
      "$OPS_API_BASE_URL/api/categories"
  )"
  printf '%s' "$response" | "$OPS_PYTHON" -c 'import json,sys; print(json.load(sys.stdin)["id"])'
}

ops_api_photo_sha256() {
  local asset_id="$1" output_file="$2"
  curl "${OPS_CURL_LOOPBACK[@]}" --insecure --silent --show-error --fail --max-time 30 \
    --cookie "$OPS_COOKIE_JAR" --cookie-jar "$OPS_COOKIE_JAR" \
    "$OPS_API_BASE_URL/api/assets/$asset_id/photo" --output "$output_file"
  [[ -s "$output_file" ]] || ops_fail "The selected photo endpoint returned an empty file."
  sha256sum "$output_file" | awk '{ print $1 }'
}

ops_capture_seed_state() {
  local output_file="$1" temp_dir="$2"
  local counts users categories assets photos sample_id photo_hash photo_files
  counts="$(ops_db_counts)"
  IFS='|' read -r users categories assets photos sample_id <<< "$counts"
  [[ "$users" =~ ^[0-9]+$ && "$categories" =~ ^[0-9]+$ && "$assets" =~ ^[0-9]+$ && "$photos" =~ ^[0-9]+$ && "$sample_id" =~ ^[0-9]+$ ]] ||
    ops_fail "Could not read the before counts from PostgreSQL."
  (( photos > 0 && sample_id > 0 )) || ops_fail "The seeded database has no photo-bearing active asset."

  photo_hash="$(ops_api_photo_sha256 "$sample_id" "$temp_dir/sample-photo.jpg")"
  photo_files=$((photos * 2))
  cat > "$output_file" <<EOF
format=geoassets-t16-state-v1
users=$users
categories=$categories
assets=$assets
photos=$photos
photo_files=$photo_files
sample_photo_asset_id=$sample_id
sample_photo_sha256=$photo_hash
EOF
  chmod 600 "$output_file"
  printf 'Captured before state: users=%s categories=%s assets=%s photo-bearing-assets=%s photo-files=%s sample-photo-sha256=%s\n' \
    "$users" "$categories" "$assets" "$photos" "$photo_files" "$photo_hash"
}

ops_state_value() {
  local key="$1" state_file="$2"
  awk -F= -v key="$key" '$1 == key { sub(/^[^=]*=/, ""); print; exit }' "$state_file"
}

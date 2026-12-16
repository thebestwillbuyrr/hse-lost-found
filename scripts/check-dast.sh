#!/usr/bin/env bash
# Сначала scripts/check-image.sh. Для проверки создаётся отдельный учебный стенд.
set -euo pipefail

export STAND_PORT=${STAND_PORT:-18081}
export COMPOSE_PROJECT_NAME="lost-found-check-$$"
out=evidence/dast
mkdir -p "$out" zap/reports
# Отдельный каталог отчётов позволяет отличить этот прогон от предыдущего.
report_dir=$(mktemp -d "$PWD/zap/reports/run.XXXXXX")
chmod a+rwx "$report_dir"
compose=(docker compose)
cleanup() {
    "${compose[@]}" logs --no-color app > "$out/app-log.txt" 2>/dev/null || true
    "${compose[@]}" down >/dev/null 2>&1 || true
}
trap cleanup EXIT
"${compose[@]}" up --no-build --wait --wait-timeout 180 app
container=$("${compose[@]}" ps -q app)
docker inspect "$container" --format 'image_id={{.Image}}' > "$out/identity.txt"
printf 'revision=%s\n' "$(docker inspect "$container" --format '{{index .Config.Labels "org.opencontainers.image.revision"}}')" >> "$out/identity.txt"
for role in anon auth; do
    if [[ "$role" == auth ]]; then
        "${compose[@]}" restart app
        "${compose[@]}" up --no-build --wait app
        ZAP_TOKEN=$(curl -fsS -H 'Content-Type: application/json' \
          -d '{"login":"user1","password":"demo-only-not-secret"}' \
          "http://127.0.0.1:$STAND_PORT/api/auth/login" | python3 -c 'import json,sys; print(json.load(sys.stdin)["accessToken"])')
        export ZAP_TOKEN
        if [[ "${GITHUB_ACTIONS:-}" == true ]]; then echo "::add-mask::$ZAP_TOKEN"; fi
    fi
    "${compose[@]}" --profile scan run --rm -v "$report_dir:/zap/wrk/reports" "zap-$role"
    test -s "$report_dir/$role.json"
    cp "$report_dir/$role.json" "$out/$role.json"
done
docker image inspect "${ZAP_IMAGE:-zaproxy/zap-stable}" --format 'zap_image={{.Id}}' >> "$out/identity.txt"
cat "$out/identity.txt"

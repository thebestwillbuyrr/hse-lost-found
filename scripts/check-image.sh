#!/usr/bin/env bash
# Выполнять из корня проекта. Требуется работающий Docker с Linux-контейнерами.
set -euo pipefail

mkdir -p evidence .trivy-cache
revision=${BUILD_REVISION:-$(git rev-parse --verify HEAD)}
image=lost-found:local
docker build --build-arg "BUILD_REVISION=$revision" --tag "$image" .
printf 'revision=%s\n' "$revision" > evidence/identity.txt
docker image inspect "$image" --format 'image_id={{.Id}} os={{.Os}} arch={{.Architecture}}' >> evidence/identity.txt
docker run --rm -v /var/run/docker.sock:/var/run/docker.sock \
    -v "$PWD/evidence:/out" anchore/syft:v1.57.1 \
    "docker:$image" -o cyclonedx-json=/out/image.cdx.json
docker run --rm -v /var/run/docker.sock:/var/run/docker.sock \
    -v "$PWD/evidence:/out" -v "$PWD/.trivy-cache:/cache" aquasec/trivy:0.76.2 \
    --cache-dir /cache image --image-src docker --scanners vuln --format json --output /out/image-scan.json "$image"
python3 - <<'PY'
import json
from pathlib import Path
out = Path("evidence")
bom = json.loads((out / "image.cdx.json").read_text())
report = json.loads((out / "image-scan.json").read_text())
if not bom.get("components") or not report.get("Results"):
    raise SystemExit("Отчёт не содержит состава или результатов сканирования")
print("Компонентов SBOM:", len(bom["components"]))
print("Записей об уязвимостях:", sum(len(r.get("Vulnerabilities") or []) for r in report["Results"]))
rows = [v for r in report["Results"] for v in (r.get("Vulnerabilities") or [])]
for level in ("CRITICAL", "HIGH", "MEDIUM", "LOW", "UNKNOWN"):
    print(level, sum(v.get("Severity") == level for v in rows))
previous = {"CVE-2026-70188", "CVE-2026-88092"}
remaining = previous.intersection(v["VulnerabilityID"] for v in rows)
print("Прежние критические находки в новом отчёте:", ", ".join(sorted(remaining)) or "не обнаружены")
print((out / "identity.txt").read_text())
PY

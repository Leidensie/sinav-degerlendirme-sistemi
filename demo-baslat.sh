#!/usr/bin/env bash
# Demo ortamını başlatır: veritabanı (Docker), API (5080) ve frontend (5173) arka planda.
# Loglar ve PID dosyaları: ${TMPDIR:-/tmp}/sds-demo/  — durdurmak için: ./demo-durdur.sh
set -euo pipefail

KOK="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CALISMA="${TMPDIR:-/tmp}/sds-demo"
mkdir -p "$CALISMA"
cd "$KOK"

calisiyor_mu() { [[ -f "$CALISMA/$1.pid" ]] && kill -0 "$(cat "$CALISMA/$1.pid")" 2>/dev/null; }

bekle() { # bekle <ad> <url> <saniye> <log>
  local ad=$1 url=$2 sure=$3 log=$4
  for ((i = 0; i < sure; i++)); do
    if curl -fsS -o /dev/null "$url" 2>/dev/null; then return 0; fi
    if ! calisiyor_mu "$ad"; then
      echo "HATA: $ad başlarken kapandı. Son satırlar ($log):" >&2
      tail -n 30 "$log" >&2
      exit 1
    fi
    sleep 1
  done
  echo "HATA: $ad $sure saniyede hazır olmadı ($url). Log: $log" >&2
  exit 1
}

[[ -f .env ]] || { echo "HATA: .env yok (cp .env.example .env ve değerleri doldurun)." >&2; exit 1; }

echo "→ Veritabanı başlatılıyor..."
docker compose up -d --wait db >/dev/null 2>&1

if calisiyor_mu api; then
  echo "→ API zaten çalışıyor."
else
  echo "→ API derleniyor ve başlatılıyor (log: $CALISMA/api.log)..."
  # Boş veritabanında demo hesapları açılsın (demo betiği). Kullanıcısı olan veritabanına dokunulmaz.
  Tohumlama__DemoVeri="${Tohumlama__DemoVeri:-true}" setsid dotnet run --project backend/src/Sds.Api >"$CALISMA/api.log" 2>&1 </dev/null &
  echo $! >"$CALISMA/api.pid"
fi
bekle api http://localhost:5080/api/saglik 180 "$CALISMA/api.log"

if calisiyor_mu web; then
  echo "→ Frontend zaten çalışıyor."
else
  [[ -d frontend/node_modules ]] || ( cd frontend && npm install --no-audit --no-fund )
  echo "→ Frontend başlatılıyor (log: $CALISMA/web.log)..."
  setsid npm --prefix frontend run dev -- --port 5173 --strictPort >"$CALISMA/web.log" 2>&1 </dev/null &
  echo $! >"$CALISMA/web.pid"
fi
bekle web http://localhost:5173 60 "$CALISMA/web.log"

echo "http://localhost:5173 hazır"

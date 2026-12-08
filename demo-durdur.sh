#!/usr/bin/env bash
# demo-baslat.sh ile açılan API ve frontend'i kapatır, veritabanı kapsayıcısını durdurur (veriler silinmez).
# Veritabanını açık bırakmak için: ./demo-durdur.sh --db-acik
set -uo pipefail

KOK="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CALISMA="${TMPDIR:-/tmp}/sds-demo"
cd "$KOK"

durdur() { # durdur <ad>
  local dosya="$CALISMA/$1.pid"
  [[ -f "$dosya" ]] || { echo "→ $1 çalışmıyor."; return; }
  local pid; pid=$(cat "$dosya")
  if kill -0 "$pid" 2>/dev/null; then
    # setsid ile ayrı süreç grubunda başlatıldı: grubun tamamı (dotnet/vite alt süreçleri dahil) kapanır.
    kill -TERM -- "-$pid" 2>/dev/null || kill -TERM "$pid"
    for _ in {1..10}; do kill -0 "$pid" 2>/dev/null || break; sleep 1; done
    kill -KILL -- "-$pid" 2>/dev/null || true
    echo "→ $1 durduruldu."
  else
    echo "→ $1 çalışmıyor."
  fi
  rm -f "$dosya"
}

durdur web
durdur api

if [[ "${1:-}" != "--db-acik" ]]; then
  docker compose stop db >/dev/null 2>&1 && echo "→ Veritabanı durduruldu (veriler korunuyor)."
fi

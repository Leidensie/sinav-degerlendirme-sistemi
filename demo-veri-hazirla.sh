#!/usr/bin/env bash
# Geliştirme veritabanını (önce ../sds-yedekler/ altına yedekleyip) SİLİP demo verisiyle yeniden kurar (yalnızca API üzerinden, sihirbazın yaptığı çağrılarla):
#   Dekanlık 2026-2027 Güz dönemini açar, bölüm başkanı dersleri ekler ve hoca@selcuk.edu.tr'yi eğitmen atar,
#   hoca BIL301'e yardimci@selcuk.edu.tr'yi yardımcı atar. 2026-2027 Güz
#     BIL301 Veri Yapıları ve Algoritmalar: Vize tamamlanmış (16.11.2026, A/B kitapçık, eşleştirme, Proje %30, 2 öğrenme çıktısı, analiz)
#                                           Final açık uçlu tamamlanmış (11.01.2027, boş puanlı liste + soru bazlı puan dosyası, 10 soru, aynı 2 çıktı)
#     MAT102 Ayrık Matematik: boş (canlı sınav girişi için)
# Örnek dosyalar: tools/ornek-veri/cikti/  (her çalıştırmada yeniden üretilir)
#
#   ./demo-veri-hazirla.sh           → geliştirme sunucuları (demo-baslat.sh: API 5080, web 5173)
#   ./demo-veri-hazirla.sh --docker  → docker compose ile açılan tam sistem (http://localhost)
set -euo pipefail

KOK="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$KOK"
DOCKER=0
[[ "${1:-}" == "--docker" ]] && DOCKER=1
VERI="$KOK/tools/ornek-veri/cikti"

env_degeri() { sed -n "s/^$1=//p" .env | tail -n 1; }
DB_ADI=$(env_degeri POSTGRES_DB); DB_ADI=${DB_ADI:-sds}
DB_KUL=$(env_degeri POSTGRES_USER); DB_KUL=${DB_KUL:-sds}
if ((DOCKER)); then
  WEB_PORT=$(env_degeri WEB_PORT); WEB_PORT=${WEB_PORT:-80}
  ADRES="http://localhost$([[ $WEB_PORT == 80 ]] || echo ":$WEB_PORT")"
  API="$ADRES/api"
else
  ADRES=http://localhost:5173
  API=http://localhost:5080/api
fi

# Üretici deterministiktir; her seferinde yeniden üretilir ki dosyalar güncel biçimde olsun (eski çıktı kalmasın).
echo "→ Örnek veri üretiliyor..."
( cd tools/ornek-veri && dotnet run -- uret >/dev/null )

echo "→ API durduruluyor, veritabanı sıfırlanıyor..."
./demo-durdur.sh --db-acik >/dev/null
((DOCKER)) && docker compose stop uygulama >/dev/null 2>&1
docker compose up -d --wait db >/dev/null 2>&1

# Silmeden önce yedek: repo dışında (varsayılan: reponun yanındaki sds-yedekler/, SDS_YEDEK_KLASORU ile değiştirilebilir).
YEDEK_KLASORU="${SDS_YEDEK_KLASORU:-$(dirname "$KOK")/sds-yedekler}"
if [[ $(docker compose exec -T db psql -U "$DB_KUL" -d postgres -Atc "SELECT 1 FROM pg_database WHERE datname = '$DB_ADI'") == 1 ]]; then
  mkdir -p "$YEDEK_KLASORU"
  YEDEK="$YEDEK_KLASORU/$DB_ADI-$(date +%Y%m%d-%H%M%S).sql"
  docker compose exec -T db pg_dump -U "$DB_KUL" "$DB_ADI" >"$YEDEK"
  echo "→ Veritabanı yedeklendi: $YEDEK"
fi

docker compose exec -T db psql -q -U "$DB_KUL" -d postgres \
  -c "DROP DATABASE IF EXISTS \"$DB_ADI\" WITH (FORCE);" -c "CREATE DATABASE \"$DB_ADI\";"

# API açılışta migration'ları uygular, demo hesaplarını ve sistem ayarlarını yazar.
# Demo hesapları yalnız bu bayrakla açılır; varsayılan temiz kurulumdur (yalnız Dekanlık ve bölüm başkanı, ortam değişkenlerinden).
export Tohumlama__DemoVeri=true
if ((DOCKER)); then
  echo "→ Docker: uygulama başlatılıyor..."
  docker compose up -d --wait uygulama >/dev/null
else
  ./demo-baslat.sh
fi

istek() { # istek <METOT> <yol> [json]  → yanıt gövdesi; hata olursa çıkar
  local yanit kod
  yanit=$(curl -sS -w '\n%{http_code}' -X "$1" "$API$2" -H "Authorization: Bearer ${TOKEN:-}" \
    -H 'Content-Type: application/json' ${3:+--data "$3"})
  kod=${yanit##*$'\n'}; yanit=${yanit%$'\n'*}
  if [[ $kod != 2* ]]; then echo "HATA: $1 $2 → $kod: $yanit" >&2; exit 1; fi
  printf '%s' "$yanit"
}

yukle() { # yukle <yol> <dosya> [ek -F alanları...]
  local yol=$1 dosya=$2; shift 2
  local yanit kod
  yanit=$(curl -sS -w '\n%{http_code}' -X POST "$API$yol" -H "Authorization: Bearer $TOKEN" \
    -F "dosya=@$dosya;type=application/octet-stream" "$@")
  kod=${yanit##*$'\n'}; yanit=${yanit%$'\n'*}
  if [[ $kod != 2* ]]; then echo "HATA: POST $yol ($dosya) → $kod: $yanit" >&2; exit 1; fi
  printf '%s' "$yanit"
}

giris() { TOKEN=$(istek POST /auth/giris "{\"eposta\":\"$1\",\"sifre\":\"$2\"}" | jq -r .token); }

echo "→ Dekanlık: 2026-2027 Güz dönemi açılıyor..."
giris dekanlik@selcuk.edu.tr 'Dekanlik.2026!'
istek POST /yonetim/donemler '{"yil":"2026-2027","donem":"Guz"}' >/dev/null

echo "→ Bölüm başkanı: dersler ekleniyor (eğitmen: hoca@selcuk.edu.tr)..."
YANIT=$(istek POST /auth/giris '{"eposta":"bolum.baskani@selcuk.edu.tr","sifre":"Baskan.2026!"}')
TOKEN=$(jq -r .token <<<"$YANIT")
BOLUM="/bolumler/$(jq -r .kullanici.bolumId <<<"$YANIT")"
KISILER=$(istek GET "$BOLUM/kullanicilar")
HOCA_ID=$(jq -r '.[] | select(.eposta == "hoca@selcuk.edu.tr") | .id' <<<"$KISILER")
YARDIMCI_ID=$(jq -r '.[] | select(.eposta == "yardimci@selcuk.edu.tr") | .id' <<<"$KISILER")
BIL=$(istek POST "$BOLUM/dersler" "{\"kod\":\"BIL301\",\"ad\":\"Veri Yapıları ve Algoritmalar\",\"yil\":\"2026-2027\",\"donem\":\"Guz\",\"ogretimTuru\":\"NormalOgretim\",\"sinif\":3,\"egitmenId\":\"$HOCA_ID\"}" | jq -r .id)
istek POST "$BOLUM/dersler" "{\"kod\":\"MAT102\",\"ad\":\"Ayrık Matematik\",\"yil\":\"2026-2027\",\"donem\":\"Guz\",\"ogretimTuru\":\"NormalOgretim\",\"sinif\":1,\"egitmenId\":\"$HOCA_ID\"}" >/dev/null

echo "→ hoca@selcuk.edu.tr: BIL301'e yardımcı atanıyor..."
giris hoca@selcuk.edu.tr 'Hoca.2026!'
istek POST "/dersler/$BIL/yardimcilar" "{\"kullaniciId\":\"$YARDIMCI_ID\"}" >/dev/null
S="/dersler/$BIL/sinavlar/Vize"

echo "→ BIL301 Vize: 1. adım (dosyalar)..."
istek POST "/dersler/$BIL/sinavlar" '{"tur":"Vize","format":"CoktanSecmeli"}' >/dev/null
istek PUT "$S/tarih" '{"sinavTarihi":"2026-11-16"}' >/dev/null
yukle "$S/dosyalar/optik" "$VERI/optik.txt" >/dev/null
yukle "$S/dosyalar/sinif-listesi" "$VERI/sinif-listesi.xlsx" >/dev/null

echo "→ 2. adım (cevap anahtarı: A ve B optikteki 000000000 satırlarından; 25 soru × 4 puan)..."
ANAHTAR_A=$(sed -n 's/^A: //p' "$VERI/cevap-anahtari.txt")
ANAHTAR_B=$(sed -n 's/^B: //p' "$VERI/cevap-anahtari.txt")
istek PUT "$S/cevap-anahtari" "$(jq -n --arg a "$ANAHTAR_A" --arg b "$ANAHTAR_B" '{
  maksPuan: 100, soruSayisi: 25, kitapcikSayisi: 2, dinamikPuan: true, cokluDogru: false,
  kitapciklar: [
    {kitapcik: "A", kaynakSatirNo: 1, cevaplar: ($a | split("")), puanlar: []},
    {kitapcik: "B", kaynakSatirNo: 2, cevaplar: ($b | split("")), puanlar: []}
  ]}')" >/dev/null
istek POST "$S/cevap-anahtari/tamamla" >/dev/null

echo "→ 3. adım (eşleştirme: önerilerin tümü onaylanır)..."
CIFTLER=$(istek GET "$S/eslestirme" | jq -c '[.oneriler[] | {optikId, listeId}]')
istek POST "$S/eslestirme/eslestir" "{\"kaynak\":\"Oneri\",\"ciftler\":$CIFTLER}" \
  | jq -r '.sayilar | "   eşleşen \(.eslesen), eşleşmemiş optik \(.optikEslesmemis), girmedi \(.listeEslesmemis)"'
istek POST "$S/eslestirme/tamamla" >/dev/null

echo "→ 4. adım (Proje %30, proje-notlari.xlsx)..."
yukle "$S/not-duzenleme/excel-yukle" "$VERI/proje-notlari.xlsx" \
  -F yeniKalemAdi=Proje -F yeniKalemTuru=AgirlikliNot -F yeniKalemAgirligi=30 \
  | jq -r '"   yazılan \(.yazilan), listede olmayan \(.listedeOlmayanlar | length), hata \(.hatalar | length)"'
istek POST "$S/not-duzenleme/tamamla" >/dev/null

echo "→ 5. adım (kitapçık eşleştirmesi + 2 öğrenme çıktısı)..."
B_A=$(sed -n 's/^B[0-9]* → A\([0-9]*\)$/\1/p' "$VERI/cevap-anahtari.txt" | jq -sc .)
istek PUT "$S/kitapcik-eslemesi" "{\"eslemeler\":{\"B\":$B_A}}" >/dev/null
istek PUT "$S/ogrenme-ciktilari" '{"ciktilar":[
  {"ogrenmeCiktisiId":null,"aciklama":"Temel veri yapılarını (dizi, bağlı liste, yığın, kuyruk, ağaç) açıklar ve uygular","sorular":[1,2,3,4,5,6,7,8,9,10,11,12]},
  {"ogrenmeCiktisiId":null,"aciklama":"Sıralama ve arama algoritmalarının zaman karmaşıklığını analiz eder","sorular":[13,14,15,16,17,18,19,20,21,22,23,24,25]}]}' >/dev/null
istek POST "$S/ogrenme-ciktilari/tamamla" | jq -r '"   sınav durumu: \(.sinav.durum), adım \(.sinav.tamamlananAdim)/5"'

istek GET "$S/analiz" | jq -r '"→ Analiz: giren \(.ozet.giren)/\(.ozet.toplam), ortalama \(.ozet.ortalama * 10 | round / 10), başarılı \(.basariliSayisi); "
  + ([.ciktilar[] | "\(.kod) ort. %\(.ortalama | floor)"] | join(", "))'

echo "→ BIL301 Final (açık uçlu): liste, 10 soru × 10 puan, soru bazlı puanlar, aynı 2 çıktı..."
F="/dersler/$BIL/sinavlar/Final"
istek POST "/dersler/$BIL/sinavlar" '{"tur":"Final","format":"AcikUclu"}' >/dev/null
istek PUT "$F/tarih" '{"sinavTarihi":"2027-01-11"}' >/dev/null
yukle "$F/dosyalar/sinif-listesi" "$VERI/sinif-listesi.xlsx" >/dev/null
istek PUT "$F/acik-uclu/soru-yapisi" '{"soruSayisi":10,"maksPuan":100,"dinamikPuan":true}' >/dev/null
yukle "$F/acik-uclu/puanlar/yukle" "$VERI/acik-uclu-puanlar.xlsx" \
  | jq -r '"   yazılan \(.yazilan), girmedi \(.girmedi), soru bazlı \(.soruSayisi) soru"'
istek POST "$F/acik-uclu/puanlar/tamamla" >/dev/null
istek POST "$F/not-duzenleme/tamamla" >/dev/null
CIKTILAR=$(istek GET "$S/ogrenme-ciktilari" | jq -c '[.ciktilar[] | .ogrenmeCiktisiId] as $id | {ciktilar: [
  {ogrenmeCiktisiId: $id[0], aciklama: "Temel veri yapılarını (dizi, bağlı liste, yığın, kuyruk, ağaç) açıklar ve uygular", sorular: [1,2,3,4,5]},
  {ogrenmeCiktisiId: $id[1], aciklama: "Sıralama ve arama algoritmalarının zaman karmaşıklığını analiz eder", sorular: [5,6,7,8,9,10]}]}')
istek PUT "$F/ogrenme-ciktilari" "$CIKTILAR" >/dev/null
istek POST "$F/ogrenme-ciktilari/tamamla" >/dev/null
istek GET "$F/acik-uclu/analiz" | jq -r '"→ Açık uçlu analiz: giren \(.ozet.giren)/\(.ozet.toplam), ortalama \(.ozet.ortalama * 10 | round / 10); "
  + ([.ciktilar[] | "\(.kod) ort. %\(.ortalama | floor)"] | join(", "))'

echo "Demo verisi hazır: $ADRES (hoca@selcuk.edu.tr / Hoca.2026!, diğer hesaplar README'de)"

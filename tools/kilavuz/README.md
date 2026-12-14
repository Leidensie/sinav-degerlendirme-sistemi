# Kullanım kılavuzu araçları

`docs/kilavuz/` altındaki dört rol kılavuzunun (Markdown + Word) ekran görüntülerini ve Word dosyalarını üretir.

## Word dosyalarını yeniden üretmek

Markdown'ı düzenledikten sonra:

```bash
pip install pypandoc_binary python-docx
python tools/kilavuz/docx_uret.py
```

`kilavuz-*.md` dosyaları görselleri gömülü `.docx`'e çevrilir (içindekiler tablosu, çerçeveli tablolar).

## Ekran görüntülerini yeniden almak

Betikler demo verisi üzerinde çalışır ve veriyi **değiştirir** (rapor gönderir, kullanıcı ekler, taslak bütünleme açar).
Önce yedek alın, sonra demo verisini yeniden kurun:

```bash
./demo-veri-hazirla.sh --docker            # yedek alır ve demo verisini sıfırdan kurar
cd tools/kilavuz && npm install
npx playwright-core install chromium        # ya da CHROME_YOLU=/yol/chrome
export BIL=$(docker exec sds-db-1 psql -U sds -d sds -Atc "select \"Id\" from dersler where \"Kod\"='BIL301'")
node 1-ekranlar.mjs && node 2-sifre-ve-rapor.mjs && node 3-taslak-sinav.mjs && node 4-cevap-anahtari.mjs
cd ../.. && ./demo-veri-hazirla.sh --docker   # demo verisini temiz haline döndürür
```

Ders verisi aktarım ekranları (`baskan-aktarim*`, `baskan-bologna*`) ayrı betikle alınır. Gerçek Bologna sitesi ve gerçek hoca adları kullanılmasın diye
uygulama, testlerdeki anonimleştirilmiş sayfaları sunan sahte siteye bağlanır (`bologna-sahte.py`, Docker ağında `bologna.selcuk.edu.tr` adıyla).
Betik bölüme "Ayşe Yıldız" kullanıcısını ekler (eşleşmeyi göstermek için), hiçbir aktarımı uygulamaz. Excel'i doldurmak için `openpyxl` gerekir:

```bash
docker compose -f docker-compose.yml -f tools/kilavuz/compose-bologna.yml up -d --wait
cd tools/kilavuz && PYTHON=python3 node 5-bologna.mjs          # PYTHON: openpyxl kurulu yorumlayıcı
cd ../.. && docker compose -f docker-compose.yml -f tools/kilavuz/compose-bologna.yml rm -sf bologna-sahte
docker compose up -d --wait uygulama                          # gerçek Bologna adresine döner
```

Ardından demo verisini yedekten ya da `./demo-veri-hazirla.sh --docker` ile geri döndürün.

Görüntüler `docs/kilavuz/ekranlar/` altına 1280×800 (uzun sayfalar tam boy) yazılır. Adres `SDS_ADRES` ile değiştirilebilir (varsayılan `http://localhost`).
Depoyu küçük tutmak için görüntüler 256 renge indirilir (boyut yaklaşık üçte bir, gözle fark yok):

```bash
python -c "from PIL import Image; import glob; [Image.open(f).convert('RGB').quantize(256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(f, optimize=True) for f in glob.glob('docs/kilavuz/ekranlar/*.png')]"
```

Tanıtım turları kapatılarak çekilir, yalnız `ortak-tanitim-turu.png` turu gösterir.

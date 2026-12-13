# Örnek veri üretici (`tools/ornek-veri`)

Gerçek okul dosyaları gelene kadar geliştirme ve testlerde kullanılan sahte veriyi üretir (GEREKSINIMLER §15).
Adlar yaygın Türkçe ad/soyadlardan rastgele birleştirilir; gerçek kişilere ait değildir. Aynı tohum her zaman aynı dosyaları üretir.

```bash
cd tools/ornek-veri
dotnet run -- uret                 # → tools/ornek-veri/cikti/ (git'e girmez)
dotnet run -- uret --tohum 7 --cikti /tmp/veri
```

| Dosya | İçerik |
|---|---|
| `sinif-listesi.xlsx` | 110 öğrenci, **gerçek dosya biçimi**: 1. satırda `OGRENCINO`, `ADSOYAD`, `SINAVNOTU` (boş); numaralar sayı hücresi |
| `sinif-listesi-obis.xlsx` | Aynı 110 öğrenci, OBİS benzeri başlık bloğu, Adı / Soyadı ayrı |
| `sinif-listesi-sube-1.xlsx`, `-sube-2.xlsx` | Aynı öğrenciler iki şubede; farklı sütun düzenleri (tek "Adı Soyadı"; "No" = sıra no, numara sayı hücresi) |
| `sinif-listesi-eski.xls` | Aynı 110 öğrenci, eski Excel 97-2003 biçimi (.xls), numaralar `000000000` biçimli sayı |
| `optik.txt` | **Gerçek dosya biçimi**: UTF-8 (BOM yok), CRLF, satırlar 100 soruluk cevap alanının sonuna kadar boşlukla dolu, son satırda satır sonu yok. Konumlar: no 0–8, sınav türü 18, kitapçık 20, ad 21–41, cevaplar 42+. İlk iki satır A ve B cevap anahtarı (`000000000`), 25 soru, 2 numarası boş, 1 hatalı numara, 1 okunamayan haneli numara, 2 girmeyen |
| `optik-1254.txt` | Aynı satırlar Windows-1254 kodlamasıyla (satır sonu boşlukları kırpılmış): kodlama algılamayı denemek için |
| `optik-hatali-satir.txt` | `optik.txt` ile aynı (UTF-8), yalnızca bir öğrencinin satırı kesik: eşleştirmede "hatalı satır" uyarısını denemek için |
| `cevap-anahtari.txt` | A ve B anahtarları (yapıştırmaya hazır) ve B→A soru eşleştirmesi |
| `proje-notlari.xlsx` | `OGRENCINO`, `ADSOYAD`, `SINAVNOTU`; 1 satır sınıf listesinde yok |
| `acik-uclu-puanlar.xlsx` | Açık uçlu puanlar, gerçek liste biçiminde: `OGRENCINO`, `ADSOYAD`, `S1..S10`, `SINAVNOTU`; girmeyenler boş (biri `GR`), 1 satırda SINAVNOTU bilerek 5 fazla |
| `acik-uclu-yalniz-puan.xlsx` | Yalnız toplam: `OGRENCINO`, `ADSOYAD`, `SINAVNOTU`; girmeyenler boş ve `G` |
| `gano.xlsx` | `OGRENCINO`, `GANO` |
| `OZET.md` | Özel durumların satır numaraları ve beklenen eşleştirme sonucu |

## Dosya okuyucularını denemek

Sistemdeki okuyucuların aynısıyla bir dosyayı okuyup sonucu yazdırır (optik için varsayılan form ayarı kullanılır):

```bash
dotnet run -- oku optik cikti/optik.txt
dotnet run -- oku sinif cikti/sinif-listesi-sube-2.xlsx
dotnet run -- oku sinif cikti/sinif-listesi-eski.xls
dotnet run -- oku puan  cikti/acik-uclu-puanlar.xlsx
dotnet run -- oku eknot cikti/proje-notlari.xlsx
dotnet run -- oku gano  cikti/gano.xlsx
dotnet run -- oku puan  cikti/sinif-listesi-obis.xlsx --sutun 5   # değer sütunu bulunamazsa elle seçim
```

Hata varsa çıkış kodu 1'dir. Üretici, `backend/tests/Sds.UnitTests/OrnekVeri` testlerinde de kullanılır
(üretilen dosyalar gerçek okuyucularla okunup özel durumların korunduğu doğrulanır).

## Soru kitapçıkları (`kitapcik/`)

Yapay zekayla cevap anahtarı okuma ve A/B eşleme denemesi için BIL301 Vize'nin 25 soruluk A ve B kitapçıkları (PDF ve DOCX).
Cevaplar `cikti/cevap-anahtari.txt` ile birebir uyumludur; B'de soruların sırası `B → A` eşlemesine göre, doğru şıkkın harfi aynı,
çeldiricilerin yeri değişiktir (şık eşlemesi de denensin diye).

- `kitapcik-A.pdf`, `kitapcik-B.docx`...: öğrenci nüshası (doğru cevap işaretsiz; yapay zeka doğru cevabı boş bırakır).
- `kitapcik-A-cevapli.pdf`...: öğretim elemanı nüshası (doğru şık kalın, sonda cevap anahtarı tablosu).

Yeniden üretmek için (python-docx ve Chromium gerekir):

```bash
python3 kitapcik/uret.py --chrome /yol/chromium
```

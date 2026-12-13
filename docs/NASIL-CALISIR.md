# SDS nasıl çalışır

Bu belge, sistemin arkasındaki kuralları kodda yazıldığı haliyle anlatır. Her başlıkta ilgili dosya ve fonksiyon adı verilmiştir.
Dosya yolları `backend/src/` altına göredir. Kural ile bu belge çelişirse doğru olan koddur; belgeyi düzeltin.

İş kurallarının neredeyse hepsi `Sds.Domain` içinde saf fonksiyon olarak durur. Veritabanına ve dosyaya erişmezler, bu yüzden birim testleri doğrudan çağırır
(`backend/tests/Sds.UnitTests/`). Servisler (`Sds.Application`) veriyi yükler, kuralı çağırır ve kaydeder.

## 1. Optik okuma ve kodlama algılama

**Dosyalar:** `Sds.Infrastructure/Dosyalar/OptikParser.cs` (`AyristirAsync`, `Ayristir`), `Sds.Infrastructure/Dosyalar/MetinKodlamasi.cs` (`Coz`),
`Sds.Domain/Optik/OptikFormatAyari.cs`, `Sds.Domain/Optik/CevapKurali.cs`, `Sds.Domain/Ogrenciler/OgrenciNoKurali.cs`.

**Kodlama algılama** (`MetinKodlamasi.Coz`) baytlara şu sırayla bakar:

1. Dosya `EF BB BF` ile başlıyorsa UTF-8 (BOM), `FF FE` ile başlıyorsa UTF-16 LE, `FE FF` ile başlıyorsa UTF-16 BE.
2. BOM yoksa dosya katı bir UTF-8 çözücüyle (`throwOnInvalidBytes: true`) okunmaya çalışılır. Hata çıkmazsa UTF-8 kabul edilir.
3. Geçersiz UTF-8 baytı varsa Windows-1254 (Türkçe) kabul edilir. Optik okuyucu yazılımları genelde bu kodlamayı üretir.

Algılanan kodlamanın adı `sinav_dosyalari.Kodlama` sütununa yazılır ve ekranda gösterilir.

**Alanların kesilmesi:** Dosya önce metne çevrilir, sonra her satır karakter indisiyle kesilir. Böylece UTF-8'de iki bayt tutan Türkçe harfler konumları kaydırmaz.
Alan konumları koda gömülü değildir. `SistemAyarlari` içindeki `OptikFormat` ayarından okunur ve yönetim panelinden değiştirilir.
`OptikFormatAyari.Varsayilan` yalnızca ilk kurulumda yazılan başlangıç değeridir: numara 0–8, sınav türü 18, kitapçık 20, ad soyad 21–41, cevaplar 42'den satır sonuna.
Dosyayı okurken kullanılan ayar sınava kopyalanır (`Sinav.OptikFormati`).

**Satır kuralları** (`OptikParser.Ayristir`):

- Yalnızca boşluk ve kontrol karakteri içeren satırlar atlanır.
- Cevap başlangıcına ulaşmayan kısa satır hata sayılır ve "hatalı satırlar" listesine girer.
- Numara alanı **kırpılmaz**. Numara her zaman alan genişliğindedir, bu yüzden baştaki ve sondaki boşluk da okunamayan hane sayılır.
- Okunamayan hane boşluk, `*` veya `-` karakteridir (`OgrenciNoKurali.OkunamayanHaneMi`).
  Alanın tamamı okunamıyorsa numara boştur ve `BOS-01`, `BOS-02` gibi geçici numara verilir (`OgrenciNoKurali.GeciciNumara`).
- Numarası tamamen `0` olan satır (`000000000`) cevap anahtarı satırıdır (`OgrenciNoKurali.AnahtarNumarasiMi`). Öğrenci sayılmaz, 2. adımda anahtar olarak önerilir.
- Aynı numara ikinci kez geçerse uyarı verilir. Ad soyad veya kitapçık boşsa da uyarı verilir.
- Soru sayısı ayarda sabit değilse, anahtar satırlarının (yoksa tüm satırların) en uzun cevap dizisinden bulunur.

**Cevaplar** (`CevapKurali.Normallestir`): A–E geçerlidir, küçük harf büyüğe çevrilir. Boşluk, `*` (çift işaretleme) ve diğer her karakter boş cevap sayılır ve `-` olarak saklanır.
Kısa kalan cevap dizisi soru sayısına kadar `-` ile tamamlanır, uzun olan kesilir.

## 2. Cevap anahtarı ayrıştırıcı

**Dosyalar:** `Sds.Domain/Sinavlar/AnahtarMetni.cs` (`Ayristir`, `Yaz`, `OptiktenAl`), `Sds.Domain/Sinavlar/CevapAnahtariKurali.cs`
(`YapiyiDenetle`, `TamamlanmaHatalari`, `DinamikPuanlar`, `Normallestir`). Arayüzde aynı kuralın kopyası `frontend/src/features/coktan-secmeli/anahtarMetni.ts` dosyasındadır.

Cevap anahtarı üç yoldan girilir: metin yapıştırma, optik dosyadaki anahtar satırını seçme ve soruları tek tek işaretleme. Üçü de aynı yapıya dönüşür.
Bu yapıda her soru, doğru şıkların sıralı birleşimidir: `"A"`, `"CD"` veya girilmemişse boş metin.

**Metin biçimi** (`AnahtarMetni.Ayristir`) karakter karakter okunur:

- Boşluklar yok sayılır. Küçük harf büyüğe çevrilir.
- `A`–`E` bir sorunun doğru şıkkıdır. `-` girilmemiş sorudur.
- `[CD]` tek bir sorudur ve C veya D doğru kabul edilir. Bunun için "Birden fazla şıkkı doğru kabul et" seçeneğinin açık olması gerekir. Kapalıysa hata verilir.
- Kapatılmamış `[`, açılmamış `]`, boş parantez ve A–E dışındaki karakterler hata verir. Hata mesajı karakterin yerini söyler.
- Metindeki soru sayısı sınavın soru sayısıyla tutmazsa uyarı verilir (`UzunlukUyarisi`).

**İptal edilen soru** ayrı bir alan değildir. Birden fazla veya tüm şıkların doğru kabul edilmesiyle gösterilir.

**Denetim iki düzeydedir.** `YapiyiDenetle` taslağın kaydedilebilmesi için çalışır. Maksimum puan 0'dan büyük ve en fazla 1000, soru sayısı 1–200 olmalıdır.
Kitapçıklar A'dan başlayarak sıralı gelmeli, aynı optik satırı iki kitapçığa anahtar olmamalıdır.
`TamamlanmaHatalari` ise adımın tamamlanabilmesi için çalışır ve eksik cevapları ve puanları arar.

**Dinamik puan** (`DinamikPuanlar`): maksimum puan sorulara eşit bölünür ve **yuvarlanmaz** (100 / 30 = 3,3333...).
Dinamik puan kapalıysa her soru puanı elle girilir. Puan 0 ile maksimum arasında ve en fazla 2 ondalık haneli olmalıdır.

**Kitapçık eşleme** (`Sds.Domain/OgrenmeCiktilari/KitapcikEslemeKurali.cs`): B, C, D kitapçıklarının her sorusunun A kitapçığında hangi soruya denk geldiği tutulur.
Soru analizi ve öğrenme çıktısı hesapları her zaman A numarasıyla yapılır.

## 3. Eşleştirme önerileri

**Dosyalar:** `Sds.Domain/Eslestirme/EslestirmeKurali.cs`, `Sds.Domain/Eslestirme/BenzerNumaraKurali.cs`, `Sds.Domain/Ogrenciler/AdSoyadKurali.cs`,
`Sds.Domain/Sinavlar/Sinav.cs` (`EslestirmeyiBaslat`, `Oneriler`, `Eslestir`), `Sds.Application/Eslestirme/EslestirmeServisi.cs`.

Eşleştirme, optik satırlarını sınıf listesindeki öğrencilerle birleştirir. Önce otomatik eşleşmeler yapılır, kalanlar için öneriler üretilir.
Öneriler hocanın onayını bekler. Her eşleşmenin kaynağı saklanır: Otomatik, Öneri veya Elle.

**Tam eşleşme** (`EslestirmeKurali.TamEslesmeler`, `Sinav.EslestirmeyiBaslat` çağırır): numarası birebir aynı olan kayıtlar otomatik eşleşir.
Numara karşılaştırması harf harf (ordinal) yapılır. Aynı numara optikte veya listede birden çok kez geçiyorsa hangisinin doğru olduğu bilinemez.
O numara otomatik eşleştirilmez, hoca elle seçer.

Kalan (eşleşmemiş ve göz ardı edilmemiş) kayıtlar için `Sinav.Oneriler` üç kuralı **bu sırayla** uygular.
Bir kurala öneri almış kayıtlar sonraki kurallara girmez.

**1. Benzer numara** (`EslestirmeKurali.Oneriler`, `BenzerNumaraKurali.FarkliHane`):

- Ölçü: aynı uzunluktaki iki numara arasındaki **Hamming uzaklığı** (aynı konumda farklı olan hane sayısı). Eşik **1**: yalnızca tek hanesi farklı numaralar benzerdir.
- İki numara da yalnızca rakamdan oluşmalıdır. Geçici numaralar (`BOS-01`) hiçbir numaraya benzemez.
- Bir kaydın birden çok adayı varsa yalnızca farkı **ilk hanede** olan aday tercih edilir (`003311079` ↔ `203311079` gibi). Yine tek aday kalmazsa öneri yapılmaz.
- Öneri iki yönde de tek ve aynı olmalıdır. Optik kaydın en iyi adayı liste öğrencisi, liste öğrencisinin en iyi adayı da o optik kayıt olmalıdır.

**2. Okunamayan hane** (`EslestirmeKurali.OkunamayanHaneOnerileri`, `BenzerNumaraKurali.JokerHane`):

- Optik numarasında en az bir rakam ve en az bir okunamayan hane varsa (`2433120 5`), okunamayan haneler **joker** sayılır.
- Uzunluk aynıysa ve okunan hanelerin hepsi listedeki numarayla tutuyorsa aday olur.
- Yalnızca tek adayı olan ve adayının da tek adayı kendisi olan çiftler önerilir (`TekVeKarsilikli`).

**3. Ad benzerliği** (`EslestirmeKurali.AdOnerileri`, `AdSoyadKurali.GucluBenzerMi`): numarası boş veya hiçbir numarayla tutmayan kayıtlar için uygulanır.
Karşılaştırmadan önce iki ad da normalleştirilir: boşluklar teke indirilir, Türkçe harfler ASCII'ye çevrilir ve büyük harf yapılır (`TurkceMetin.AsciiBuyukHarf`).
Optik okuyucular Ç, Ş gibi harfleri yazamayabildiği için bu gereklidir. Ardından şu üç koşuldan biri aranır:

- İki ad aynıdır.
- Optikteki ad en az iki kelimedir ve listedeki adın başıdır. Optikteki ad alanı kısa olduğu için ad kesilmiş olabilir.
- İki adın da uzunluğu en az **8** karakterdir (`HarfHatasiEnKisaAd`) ve aralarındaki **Levenshtein (düzenleme) uzaklığı 1**'dir.
  Bir harf değişmiş, eklenmiş veya düşmüş olabilir (`TekHarfFarkliMi`). Kısa adlarda tek harf farkına göz yumulmaz, çünkü yanlış eşleşme riski yüksektir.

Ad önerisi de yalnızca tek ve karşılıklı adaylarda yapılır. Listede aynı adlı iki öğrenci varsa öneri çıkmaz.

**"Ad farklı" işareti** (`AdSoyadKurali.UyumluMu`) eşleşmiş satırda optik ve listedeki adlar uyuşmuyorsa gösterilen bir ipucudur, kural değildir.
ASCII'ye indirilmiş adlardan biri diğerinin başıysa ad uyumlu sayılır.

**İki sınıf listesi** (`Sds.Domain/Ogrenciler/ListeBirlestirme.cs`): aynı numara iki listede aynı adla geçiyorsa tek kayıt sayılır ve uyarı verilir.
Farklı adla geçiyorsa hata verilir ve o numaralı kayıtların hiçbiri alınmaz.

## 4. Puan ve yuvarlama

**Dosyalar:** `Sds.Domain/Puanlama/PuanlamaKurali.cs` (`HamPuan`), `Sds.Domain/Puanlama/DuzeltilmisPuanKurali.cs` (`Hesapla`),
`Sds.Domain/Puanlama/EkNotKurali.cs`, `Sds.Domain/Puanlama/AcikUcluPuanKurali.cs`, `Sds.Domain/Sinavlar/PuanYuvarlama.cs` (`TamSayiya`, `Gosterim`),
`Sds.Domain/Sinavlar/Sinav.NotDuzenleme.cs`.

**Ham puan, çoktan seçmeli** (`PuanlamaKurali.HamPuan`): öğrencinin kendi kitapçığının anahtarıyla, doğru cevaplanan soruların puanları toplanır.
Çoklu doğruda doğru şıklardan biri yeterlidir. Boş veya geçersiz cevap puan almaz. Yanlış cevap puan düşürmez.

**Ham puan, açık uçlu** (`AcikUcluPuan.Toplam`):

- En az bir soru puanı doluysa ham puan soru puanlarının toplamıdır. Boş soru 0 sayılır.
- Soru puanı yoksa dosyadaki SINAVNOTU kullanılır.
- İkisi de boşsa öğrenci "Girmedi" sayılır. 0 yazıyorsa öğrenci sınava girmiş ve 0 almıştır.
- SINAVNOTU soru puanlarının toplamıyla uyuşmazsa uyarı verilir ve toplam kullanılır (`UyusmazlikUyarisi`).
- Bir soru puanı negatif olamaz ve sorunun tam puanını aşamaz. Tam puan 33,333... gibi sonsuz ondalıksa üst sınır 2 haneye yukarı yuvarlanır (`UstSinir`), böylece 33,34 kabul edilir.

**Düzeltilmiş puan** (`DuzeltilmisPuanKurali.Hesapla`):

```
puan = sınav puanı × (100 − Σ ağırlık) / 100
     + Σ (kalem notu × kalem ağırlığı / 100)      (ağırlıklı not kalemleri, ör. Proje %30)
     + Σ ek puan                                    (ek puan kalemleri, ör. Bonus +5, ceza −5)
düzeltilmiş puan = TamSayiya( [0, maks] aralığına kırpılmış puan )
```

Sınav puanı, tabloda görünen ham puandır: yuvarlanmış hesap ya da elle girilmiş değer. Girilmemiş kalem değeri 0 sayılır.
Ağırlıkların toplamı %100'ü geçemez (`EkNotKurali.AgirlikToplaminiDenetle`). Ek puan −maks ile +maks arasında, ağırlıklı not 0–100 arasında olmalıdır.
Elle girilmiş düzeltilmiş puan varsa hesaplanan değerin yerine geçer.

**Yuvarlama tek yerde yapılır** (`PuanYuvarlama.TamSayiya`). İki adımlıdır:

1. Önce 6 ondalık haneye yuvarlanır. Dinamik puanların toplamı 49,9999999... çıkabilir, bu adım hesaplama artığını siler. Gerçek bir puan farkı (en az 0,01) bundan etkilenmez.
2. Sonra en yakın tam sayıya, **yarım yukarı** yuvarlanır (`MidpointRounding.AwayFromZero`): 72,5 → 73.

Soru puanları yuvarlanmaz. Öğrencinin sınav puanı, düzeltilmiş puanı ve dönem ağırlıklı ortalaması tam sayıya yuvarlanır.
Harf notu yuvarlanmış değere göre verilir. Ekranda ondalık değerler 2 haneyle gösterilir (`PuanYuvarlama.Gosterim`).

**Elle düzeltme** (`Sinav.NotDuzenleme.cs`): her değişiklik `sinav_elle_duzeltmeler` tablosuna yeni bir satır olarak eklenir. Eski satırlar silinmez.
Satırda eski değer, yeni değer, o anda hesaplanan değer, açıklama, kullanıcı ve zaman tutulur. Yeni değeri boş olan satır, düzeltmenin geri alındığını gösterir.

## 5. Standart sapma ve özet istatistikler

**Dosyalar:** `Sds.Domain/Puanlama/OzetIstatistik.cs` (`Hesapla`), `Sds.Domain/OgrenmeCiktilari/SinavAnalizKurali.cs` (`BasariOrani`, `PuanDagilimi`, `Sorular`),
`Sds.Domain/Raporlama/SinavFormuKurali.cs` (`Hesapla`).

`OzetIstatistik.Hesapla` yalnızca sınava girenlerin puanlarını alır. Girmeyenler yalnızca toplam öğrenci sayısında görünür.

- **Ortalama:** puanların toplamı / giren sayısı.
- **Medyan:** sıralı listenin ortası. Giren sayısı çiftse ortadaki iki değerin ortalaması alınır.
- **Standart sapma:** **örneklem** standart sapmasıdır, `n − 1`'e bölünür. Excel'deki `STDSAPMA` (`STDEV.S`) ile aynı sonucu verir.
  Formül: `√( Σ (p − ortalama)² / (n − 1) )`. Tek öğrenci girdiyse 0'dır, kimse girmediyse boştur.
  Karekök `double` ile alınır, diğer hesaplar `decimal` ile yapılır.

Sınav analiz raporundaki diğer değerler:

- **Başarı oranı** (`SinavAnalizKurali.BasariOrani`): sınava girenlerden geçme eşiği ve üzerinde puan alanların yüzdesi. Eşik, sınavın kural snapshot'ından alınır (varsayılan 60).
- **Puan dağılımı** (`PuanDagilimi`): puan maksimuma oranlanır ve 0–10, 10–20 ... 90–100 aralıklarına bölünür. Alt sınır aralığa dahildir, 100 son aralığa düşer.
- **Soru analizi** (`Sorular`): her soru için doğru cevaplayanların yüzdesi ve kitapçık bazında şık dağılımı. Soru numarası her zaman A kitapçığına göredir.

TF-BM-SBA-01 formunda (`SinavFormuKurali.Hesapla`) ortalama ve standart sapma düzeltilmiş puandan, sınavın kendi ölçeğinde hesaplanır.
"0–15 hariç" ortalaması, 100 üzerinden 0–15 aralığına düşen öğrencileri dışarıda bırakır. Liste sayfasında ham puanların ortalaması ayrıca gösterilir.

## 6. Öğrenme çıktısı başarısı

**Dosyalar:** `Sds.Domain/OgrenmeCiktilari/CiktiBasariKurali.cs` (`OgrenciBasarisi`, `Sinif`), `Sds.Domain/Sinavlar/Sinav.OgrenmeCiktilari.cs`,
`Sds.Application/Analiz/` (analiz servisleri), `Sds.Domain/Notlandirma/DonemNotuKurali.cs` (`CiktiBasarisi`).

Bir çıktının soru kümesine S, bir sorunun puanına p(s), öğrencinin o sorudan aldığı puana a(i,s) denir. Çoktan seçmelide a(i,s), doğruysa p(s), değilse 0'dır.
Açık uçluda ise girilen soru puanıdır. Soru numaraları A kitapçığına göredir.

- **Öğrenci çıktı başarısı** (`OgrenciBasarisi`): `Σ a(i,s) / Σ p(s) × 100` (s ∈ S).
- **Çıktı başarı oranı (sınıf)** (`Sinif`): sınava girenlerin öğrenci çıktı başarılarının ortalaması.
- **Çıktıya ulaşan öğrenci oranı:** öğrenci çıktı başarısı eşik ve üzerinde olanların yüzdesi. Eşik sınavın kural snapshot'ından gelir (varsayılan %50).

Değerler hesapta yuvarlanmaz, yalnızca gösterimde yuvarlanır. Çıktıya soru bağlanmadıysa veya soruların toplam puanı 0 ise başarı hesaplanamaz.
Bu durumda değer boş kalır, %0 gösterilmez. Çoktan seçmeli ve açık uçlu sınavlarda aynı kural kullanılır.

**Dönem düzeyinde** (`DonemNotuKurali.CiktiBasarisi`) öğrencinin vize ve etkin sınavdaki çıktı başarıları sınav ağırlıklarıyla ortalanır.
Çıktının bulunmadığı veya hesaplanamadığı sınav hesaba katılmaz ve ağırlıklar kalan sınava yeniden dağıtılır.

## 7. Dönem hesabı

**Dosyalar:** `Sds.Domain/Notlandirma/DonemNotuKurali.cs` (`HarfNotuKurali.Harf`, `DonemNotuKurali.Etkin`, `AgirlikliOrtalama`, `Durum`, `Hesapla`, `Ozet`),
`Sds.Domain/Notlandirma/DonemHesabi.cs` (`Hesapla`), `Sds.Domain/Notlandirma/NotlandirmaYonetmeligi.cs`, `Sds.Application/DonemDegerlendirme/DonemDegerlendirmeServisi.cs`.

`DonemHesabi.Hesapla`; tamamlanmış sınavları ve kural snapshot'ını alır ve raporu üretir.

1. **Öğrenciler:** sınavların not tablolarındaki öğrenciler (göz ardı edilenler hariç) numaraya göre birleştirilir.
   Öğrenci ana listelerden birinde yoksa "eksik" diye işaretlenir. Ana listeler vize ve finaldir, final yoksa bütünlemedir.
2. **Sınav puanı:** her sınavın düzeltilmiş puanı kullanılır. Maksimum puan 100 değilse 100'e ölçeklenir ve yuvarlanır (`HarfNotuKurali.YuzlukPuan`).
3. **Etkin sınav** (`Etkin`): öğrenci bütünlemeye girdiyse final ve bütünlemeden yüksek olanı alınır. Eşitlikte final sayılır.
   Final yok ama bütünleme varsa bütünleme kullanılır.
4. **Ağırlıklı ortalama** (`AgirlikliOrtalama`): `TamSayiya( (vize × Vize% + etkin × Final%) / 100 )`. Girilmemiş sınav 0 sayılır.
   Varsayılan yönetmelikte vize %40, final %60'tır.
5. **Harf** (`HarfNotuKurali.Harf`): yuvarlanmış ortalamadan büyük olmayan en yüksek alt sınırın harfi verilir.
   Varsayılan şema: AA 90, BA 85, BB 80, CB 70, CC 60, DC 50, FF 0.
6. **Durum** (`Durum`):
   - Harf şartlı harflerdense (varsayılan DC) durum "Şartlı" olur. GANO sistemden kaldırıldı (GEREKSINIMLER-v2 §5).
   - Diğer harflerde ortalama ≥ geçme eşiği (varsayılan 60) ise Geçti, değilse Kaldı.
7. **Hiçbir sınava girmeyen** öğrenci FF ve Kaldı olur. Ancak "Sınavlara girmedi" diye ayrı sayılır ve "Giren" sayısına katılmaz.
8. **Özet** (`Ozet`): başarı oranı Geçti / Giren × 100'dür ve şartlılar başarılı sayılmaz. Harf dağılımı ve ağırlıklı puan istatistiği yalnızca girenlerden hesaplanır.

Notlar her açılışta tamamlanmış sınavlardan yeniden okunur, saklanmaz.

## 8. Kural snapshot'ı

Yönetici ayarları değiştirebilir, ama tamamlanmış işlerin raporları değişmemelidir. Bu yüzden hesapta kullanılan kurallar kaydın içine kopyalanır.

| Ne zaman | Ne kopyalanır | Nereye | Kod |
|---|---|---|---|
| Optik dosya yüklenince | Optik alan konumları | `sinavlar.OptikFormati` | `Sinav.OptikYukle` |
| "Kaydet ve Analizi Gör" | Analiz eşikleri (geçme 60, çıktı %50) ve harf şeması | `sinavlar.AnalizKurallari`, `sinavlar.HarfSemasi` | `Sinav.Tamamla` |
| Öğrenme çıktısı sınava eklenince | Çıktının metni | `sinav_ciktilari.Aciklama` | `Sinav.OgrenmeCiktilari.cs` |
| Dönem raporu ilk açılınca | Notlandırma yönetmeliği (ağırlıklar, eşikler, şartlı harfler, şema) | `donem_degerlendirmeleri.Kurallar` | `DonemDegerlendirmeServisi.KayitAsync` |

- Taslak sınav güncel ayarları kullanır. Not düzenleme ekranındaki harf sütunu taslakta güncel şemayı, tamamlanmış sınavda snapshot'ı gösterir (`NotDuzenlemeServisi`).
- Sınav "Düzenlemeye aç" ile taslağa dönerse yeniden tamamlanırken kurallar yeniden kopyalanır.
- Dönem raporunda hoca "Güncel kurallarla yeniden hesapla" ile snapshot'ı yenileyebilir (`DonemDegerlendirmeServisi.YenidenHesaplaAsync`).
- Ayarların kendisi `sistem_ayarlari` tablosunda JSON olarak durur (`Sds.Application/Ayarlar/SistemAyarlari.cs`, `AyarYonetimServisi.cs`).

## 9. JWT ve güvenlik damgası

**Dosyalar:** `Sds.Api/Kimlik/JwtTokenUretici.cs` (`Uret`), `Sds.Api/Kimlik/KimlikKurulumu.cs` (`AddSdsKimlik`, `OturumuDogrulaAsync`),
`Sds.Application/Auth/AuthServisi.cs` (`GirisYapAsync`, `OturumGecerliMiAsync`, `SifreDegistirAsync`), `Sds.Domain/Kullanicilar/Kullanici.cs` (`DamgayiYenile`),
`Sds.Infrastructure/Kimlik/SifreHasher.cs`.

- **Şifre:** ASP.NET Core Identity `PasswordHasher` (PBKDF2) ile saklanır. Düz şifre hiçbir yerde tutulmaz.
- **Token:** başarılı girişte HMAC-SHA256 ile imzalı bir JWT üretilir. İçinde kullanıcı kimliği, ad, e-posta, roller,
  "şifre değiştirmeli" bayrağı ve **güvenlik damgası** bulunur. Süresi `Jwt__SureDakika` ayarından gelir (varsayılan 480 dakika).
  İmza anahtarı `.env` dosyasındaki `Jwt__Anahtar` değeridir ve en az 32 bayt olmalıdır, yoksa API açılmaz.
- **Doğrulama:** yayıncı, hedef, imza ve süre denetlenir. Saat farkına 1 dakika tolerans tanınır.
- **Güvenlik damgası:** her kullanıcının rastgele bir `GuvenlikDamgasi` değeri vardır. Şifre değişince, şifre sıfırlanınca veya hesap pasifleşince yenilenir (`Kullanici.DamgayiYenile`).
  İmzası geçerli her token için `OturumuDogrulaAsync`, `AuthServisi.OturumGecerliMiAsync`'i çağırır.
  Bu fonksiyon kullanıcının hâlâ aktif olduğunu ve token'daki damganın veritabanındakiyle aynı olduğunu kontrol eder.
  Tutmazsa istek 401 alır. Böylece eski token'lar süreleri dolmadan geçersiz olur.
- **Şifre değiştirme zorunluluğu:** varsayılan politika, token'da `SifreDegistirmeli = true` olan kullanıcıyı reddeder.
  Bu kullanıcı yalnızca `SifreDegistirmeIzinli` politikalı uçlara (şifre değiştirme, kimlik bilgisi) erişebilir. Şifre değişince yeni token verilir.
- **Roller ve politikalar** (`Sds.Api/Kimlik/Politikalar.cs`): roller `[Flags] Rol` (Dekanlik, OgretimElemani, BolumBaskani, Yardimci), bir kullanıcı birkaçını taşıyabilir.
  `Dekanlik` fakülte uçları, `DersPanosu` öğretim elemanı ya da yardımcı rolü ister. `BolumBaskani`, `BolumErisimHandler` ile rotadaki `{bolumId}` bölümünün başkanı olmayı ister.
  `DersErisimi`, `DersErisimHandler` ile rotadaki `{dersId}` dersinin eğitmeni ya da yardımcısı olmayı, `DersSorumlusu` yalnız eğitmeni olmayı ister.
  Ders yoksa da 403 döner, böylece başkasının dersinin var olup olmadığı belli olmaz. Varsayılan politika her uç için geçerlidir (fallback). Anonim uçlar açıkça işaretlenir.
  Tek istisna gönderilmiş rapordur (bölüm 13): `DersErisimHandler`, dersle bağı olmayan bölüm başkanına (kendi bölümü) ve Dekanlığa yalnız GET
  isteğinde ve yalnız raporun ekranlarında (ders başlığı, o sınavın analizi, dönem değerlendirmesi) izin verir; ders detayında `Rolum` "Okuyucu" olur.
- **Frontend:** token tarayıcının `localStorage` alanında saklanır (`frontend/src/lib/oturumDeposu.ts`).
  Her isteğe `Authorization: Bearer ...` başlığıyla eklenir (`frontend/src/lib/api.ts`, `apiIstegi`).
  401 gelirse `sds:oturum-sona-erdi` olayı yayınlanır, `OturumProvider` oturumu kapatır ve kullanıcı giriş sayfasına döner.

## 10. Giriş kilidi

**Dosyalar:** `Sds.Domain/Kullanicilar/GirisDenemesi.cs` (`GirisKilidiKurali`, `HataliDenemeKaydet`, `KilitliMi`), `Sds.Application/Auth/AuthServisi.cs` (`GirisYapAsync`),
`Sds.Api/Altyapi/HataYakalayici.cs`.

- Sayaç kullanıcıya değil **e-posta adresine** bağlıdır ve `giris_denemeleri` tablosunda tutulur. E-posta küçük harfe çevrilir.
  Kayıtlı olmayan bir e-posta da aynı şekilde kilitlenir. Böylece kilit davranışı adresin sistemde olup olmadığını belli etmez.
- Varsayılan kural (`GirisKilidiKurali.Varsayilan`): **5** art arda hatalı denemeden sonra **5 dakika** kilit.
- Kilitliyken şifre hiç denenmez. Hatalı denemede kalan hak sayısı mesajda söylenir.
- Kilit süresi dolduktan sonraki ilk hatalı deneme sayacı sıfırdan başlatır. Başarılı girişte sayaç kaydı silinir.
- Kilit hatası `GirisKilitliHatasi` olarak fırlatılır. `HataYakalayici` bunu **429 Too Many Requests** yanıtına çevirir ve `Retry-After` başlığına kalan saniyeyi yazar.
- Doğru şifreyle giren ama pasif olan hesap ayrı bir mesajla reddedilir.

## 11. Bir isteğin yolu

Örnek istek: hoca sınav tarihini değiştiriyor, `PUT /api/dersler/{dersId}/sinavlar/vize/tarih`.

1. **Tek imaj** (kök `Dockerfile`, Docker Compose ve Render): derlenmiş React uygulaması API'nin `wwwroot` klasöründedir. `ArayuzSunucusu`
   statik dosyaları sunar, `/api/` dışındaki bilinmeyen yollara `index.html`'i verir (istemci tarafı yönlendirme), bilinmeyen `/api` yolları 404 olur.
   Yerel geliştirmede arayüzü Vite sunar ve `/api` isteklerini proxy ile API'ye aktarır (`frontend/vite.config.ts`).
2. **Middleware sırası** (`Sds.Api/Program.cs`):
   - `UseExceptionHandler` en dışta durur. Sonraki adımlardan fırlayan hataları `HataYakalayici` yakalar ve ProblemDetails JSON'una çevirir.
     `IsKuraliHatasi` 400, `BulunamadiHatasi` 404, `KimlikDogrulamaHatasi` 401, `GirisKilitliHatasi` 429, diğer hatalar 500 olur. Yalnızca 500 hataları günlüğe yazılır.
   - `UseAuthentication` JWT'yi doğrular, ardından güvenlik damgası kontrolü için veritabanına bakar (bölüm 9).
   - `UseAuthorization` uç noktanın politikasını uygular. `SinavlarController` `DersErisimi` politikasını taşıdığı için `DersErisimHandler`
     `DersServisi.ErisimAsync` ile `ders_egitmenleri` ve `ders_yardimcilari` tablolarına bakar.
   - Controller'dan önce ve sonra global MVC filtreleri çalışır (`Program.cs`, `AddControllers`): `ArsivFiltresi` arşiv dönemindeki derse yazmayı 409 ile durdurur,
     `IslemKaydiFiltresi` başarılı isteği işlem kaydına yazar, `RaporTaslakFiltresi` gönderilmiş raporu taslağa döndürür (bölüm 12 ve 13).
   - `MapControllers` isteği eşleşen controller metoduna yönlendirir. `{tur}` değeri `SinavTuru` enum'una çevrilir, gövde JSON'dan `SinavTarihiIstegi`'ne okunur.
3. **Controller** (`Sds.Api/Controllers/SinavlarController.cs`, `TarihBelirle`): yalnızca servisi çağırır, iş mantığı içermez.
4. **Servis** (`Sds.Application/Sinavlar/SinavServisi.cs`, `TarihBelirleAsync`): `ISinavDeposu.GetirVeyaHataAsync` ile sınavı yükler.
   Sınav yoksa `BulunamadiHatasi` fırlatılır.
5. **Depo** (`Sds.Infrastructure/Depolar/SinavDeposu.cs`): EF Core sorgusu (`TamSorgu`) sınavı alt kayıtlarıyla birlikte PostgreSQL'den okur.
6. **Domain** (`Sds.Domain/Sinavlar/Sinav.cs`, `SinavTarihiBelirle`): kural burada denetlenir: tarih 2000–2099 aralığında olmalıdır.
   Geçersizse `IsKuraliHatasi` fırlatılır ve 1. adımdaki yakalayıcı bunu 400 yanıtına çevirir.
7. **Kaydetme** (`Sds.Infrastructure/Veritabani/SdsDbContext.cs`, `KaydetAsync`; servis bunu `IBirimIs` arayüzü üzerinden görür):
   EF Core değişen alanları tek bir `UPDATE` ile yazar. Tekillik ihlali olursa (aynı anda iki istek) hata 500 yerine anlaşılır bir `IsKuraliHatasi`'na çevrilir.
8. **Yanıt:** servis güncel `SinavDto`'yu döner. JSON'da enum'lar metin olarak yazılır (`JsonStringEnumConverter`). Frontend'de TanStack Query ilgili sorguları yeniler.

Servisler, depolar ve okuyucular `Sds.Application/DependencyInjection.cs` ile `Sds.Infrastructure/DependencyInjection.cs` içinde kaydedilir.
Saat `TimeProvider` üzerinden alınır, bu sayede testler zamanı sabitleyebilir.

## 12. İşlem kayıtları

**Dosyalar:** `Sds.Api/Altyapi/IslemKaydiFiltresi.cs` (`IslemAttribute`, `IslemKaydiYokAttribute`, `IslemKaydiFiltresi`), `Sds.Domain/IslemKayitlari/IslemKaydi.cs`,
`Sds.Application/IslemKayitlari/IslemKayitlari.cs` (`IslemKaydiServisi.Sorgu`, `IslemBaglami`), `Sds.Infrastructure/Depolar/IslemKaydiDeposu.cs`.

- Veri değiştiren her uç (POST/PUT/DELETE) `[Islem(tür, açıklama)]` ile işaretlidir; bilerek kaydedilmeyen uç `[IslemKaydiYok(gerekçe)]` taşır.
  `IslemKayitlariTestleri.Her_degistirme_ucu_islem_kaydi_icin_isaretlidir` işaretsiz uç bırakmaz.
- Filtre işlem **başarılı olduktan sonra** yazar; hata veren istek kaydedilmez. Tek istisna yapay zeka çağrısıdır: servis hatası (503) da "Başarısız: …" ekiyle kaydedilir. Kayıt yazılamazsa istek bozulmaz, hata günlüğe düşer.
- Kim: token'daki kullanıcı (girişte yanıttaki kullanıcı). Rol isteğin bağlamından çıkar: `{bolumId}` rotası Bölüm Başkanı, `/api/yonetim` Dekanlık,
  `{dersId}` rotası o dersteki rol (eğitmen ise Öğretim Elemanı, yardımcı ise Yardımcı Öğretim Elemanı). Yardımcının işlemi kendi kimliğiyle yazılır.
- Ayrıntı, eylemin argümanlarının JSON'udur (dosyada ad ve boyut). Giriş ve şifre değiştirmede ayrıntı yazılmaz. Servis ek bilgiyi
  `IslemBaglami.Ekle` ile ekleyebilir (örn. yapay zeka çağrısında model adı).
- Görünürlük (`IslemKaydiServisi.Sorgu`): Dekanlık tümü (`Fakulte`), bölüm başkanı kendi bölümü (`Bolum`), öğretim elemanı kendisi ve kendi derslerindeki
  yardımcıları, yardımcı yalnız kendisi (`Kendi`). İstenen kapsam rolle uyuşmazsa 403. Tarih aralığı Türkiye saatine (+03:00) göre, bitiş günü dahil.
  Ekranda en yeni 1000, Excel'de en yeni 20000 kayıt.

## 13. Rapor gönderme

**Dosyalar:** `Sds.Domain/Raporlar/RaporGonderimi.cs`, `Sds.Application/Raporlar/RaporGonderimServisi.cs`, `Sds.Api/Controllers/RaporlarController.cs`,
`Sds.Api/Altyapi/RaporTaslakFiltresi.cs`, `Sds.Api/Kimlik/DersErisimHandler.cs`.

- Ders başına her sınav analizi ve dönem değerlendirmesi için bir kayıt; durum **Taslak → Gönderildi → (Revizyon İstendi → Taslak) …**, her geçiş `rapor_durum_gecmisi`'ne yazılır.
- Yalnız dersin eğitmeni gönderir (`DersSorumlusu`). Sınav analizi için sınav tamamlanmış, dönem değerlendirmesi için Vize + Final/Bütünleme tamamlanmış olmalıdır.
  Revizyon istenmiş rapor doğrudan yeniden gönderilebilir.
- Bölüm başkanı yalnız kendi bölümünün **Gönderildi** durumundaki raporlarını görür ve açıklamalı revizyon ister; Dekanlık tümünü görür, revizyon istemez.
- **Taslağa dönüş:** `RaporTaslakFiltresi`, ders rotasında içerik değiştiren bir işlem (sınav oluşturma/silme, sınav girişi, cevap anahtarı, eşleştirme,
  not değişikliği, ek not, öğrenme çıktısı, adım tamamlama) başarılı olunca `TaslagaDondurAsync`'i çağırır. O sınavın analizi ve, her sınav dönem notunu
  etkilediği için, dönem değerlendirmesi Taslak'a döner. Geçmişe "Sistem" adıyla nedeniyle yazılır.
- **İyi / orta / kötü kağıtlar** (`Sds.Domain/Raporlama/SinavFormuKurali.cs`): her gruptan n kağıt (1–10, varsayılan 1). İyi en yüksek n, Kötü en düşük n,
  Orta sınıf ortalamasına en yakın n puan; eşitlikte küçük öğrenci numarası önce. Yalnız soru bazlı puanı olan öğrenciler aday olur; gruplar örtüşebilir.
  Çoktan seçmelide kağıtta soru soru verilen cevap, öğrencinin kendi kitapçığındaki doğru şık, D/Y/B ve puan yer alır. n, `?kagit=` ile analiz ekranına,
  TF-BM-SBA-01'in İOK Kağıt sayfasına ve ayrı İOK Excel'ine aynı şekilde geçer.

## 14. Yapay zeka (Google Gemini)

**Dosyalar:** `Sds.Application/YapayZeka/IYapayZekaServisi.cs` (arayüz, `BosYapayZekaServisi`, `YapayZekaHatasi`),
`Sds.Application/YapayZeka/YapayZekaIslemServisi.cs`, `Sds.Application/YapayZeka/OneriTemizleyici.cs`,
`Sds.Infrastructure/YapayZeka/GeminiYapayZekaServisi.cs` + `Istemler.cs`, `Sds.Api/Controllers/YapayZekaController.cs`,
`Sds.Domain/Sinavlar/Sinav.Metinler.cs`, `Sds.Domain/OgrenmeCiktilari/SikEslemeKurali.cs`.

- **Yapılandırma:** `YapayZeka__ApiKey` doluysa `GeminiYapayZekaServisi`, boşsa `BosYapayZekaServisi` kaydedilir. Boş servis her çağrıda
  "yapılandırılmadı" der, arayüz yapay zeka düğmelerini gizler; tüm işler elle yapılabilir. Model `YapayZeka__Model` (varsayılan `gemini-flash-latest`).
- **Çağrı:** `POST {ApiUrl}/models/{model}:generateContent`, anahtar yalnız `x-goog-api-key` başlığında (URL'de ve logda yok). Yanıt biçimi
  `responseMimeType: application/json` + `responseSchema` ile sabitlenir. PDF satır içi (base64) gider, DOCX'in metni sunucuda çıkarılıp gönderilir.
  Zaman aşımı 120 sn. HTTP 401/403/404/429/5xx, güvenlik engeli, yarıda kesilen ya da bozuk yanıt `YapayZekaHatasi` olur → 503 ve Türkçe mesaj.
- **Gizlilik:** Gemini'ye yalnız soru/şık metinleri, çıktı açıklamaları ve toplu sayılar gider (`DegerlendirmeVerisi`: giren sayısı, ortalama,
  başarı oranı, soru doğru oranları, en çok seçilen yanlış şık oranı, çıktı başarıları). Öğrenci adı ve numarası hiçbir istekte yoktur.
- **Önizleme ve onay:** Öneri uçları hiçbir şeyi kaydetmez. `OneriTemizleyici` aralık dışı soru/çıktı numaralarını, geçersiz şık eşlemelerini ve
  tekrarları atar. Kalıcı olan yalnız öğretim elemanının onayladıklarıdır:
  - (a) Soru kitapçığı → önizleme tablosu → "Onayla ve Anahtara Aktar": metinler `sinavlar.KitapcikMetinleri`'ne yazılır, doğru cevaplar (ve elle
    puanda puanlar) cevap anahtarı formuna aktarılır. İşaretsiz sorunun mevcut cevabı korunur. Anahtar yine adımın kendi kaydıyla kesinleşir.
  - (b) Kitapçık eşleştirme önerisi iki kitapçığın onaylı metnini ister; önerilen A numaraları ve şık eşlemeleri alanlara dolar, "Eşleştirmeyi Kaydet" ile kesinleşir.
  - (c) Soru–çıktı önerisi ekrandaki (kaydedilmemiş olabilir) çıktılarla ve onaylı A metinleriyle yapılır. Kabul edilen öneriler matrise **eklenir**, mevcut işaretler silinmez.
  - (d) Değerlendirme taslağı düzenlenip kaydedilir (`PUT .../degerlendirme`, en fazla 4000 karakter); TF-BM-SBA-01'deki "Sınavın Değerlendirmesi" kutusuna yazılır.
    Kaydetmek içerik değişikliği sayılır: gönderilmiş rapor Taslak'a döner.
- **Şık eşlemesi:** "CABD" = bu kitapçığın A şıkkı A kitapçığında C, B şıkkı A, … (`SikEslemeKurali`: ilk k harfin bir sıralaması, k 2–5).
  A dışındaki tüm kitapçıklarda tüm sorulara girilirse şık dağılımı A adlarıyla tek grupta birleşir; eksikse kitapçık kitapçık gösterilir.
- **İşlem kaydı:** her yapay zeka ucu `[Islem(IslemTuru.YapayZeka)]` taşır; servis çağrıdan önce `IslemBaglami`'na "Model: …" ekler.
  Servise gitmeden reddedilen istek (400: dosya türü, eksik metin) kaydedilmez.
- **Testler gerçek API'yi çağırmaz:** birim testleri sahte `HttpMessageHandler` ve kaydedilmiş örnek yanıtlarla (`tests/Sds.UnitTests/YapayZeka/Ornekler`),
  entegrasyon testleri `SahteYapayZeka` ile çalışır.

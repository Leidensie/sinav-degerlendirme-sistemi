# SDS – Son düzenlemeler özeti (`son-duzenlemeler` branch'i)

Branch main'den açıldı. Üçüncü turun sonunda PR ile main'e merge edildi ve `v1.0` etiketi kondu. Aşama 0–11'in özeti: `git show 3021447:docs/ozet.md`.
Ayrıntılı ilerleme: `docs/ILERLEME.md` › Son düzenlemeler.

## Yapılanlar

1. **Her sayfada bilgi kutusu.** Başlığın yanında "Bilgi" düğmesi var; kutu başlığın hemen altında açılıyor. Açık/kapalı durumu sayfa bazında
   tarayıcıda (`localStorage`, `sds.bilgi.<anahtar>`) saklanıyor, ilk açılışta açık geliyor. Sihirbazda her adımın ve iki sınav türünün kendi metni ve
   kendi durumu var. Yazdırırken kutu ve düğme görünmüyor.
   - **Metinlerin tek dosyası: `frontend/src/lib/bilgiMetinleri.ts`.** Düzeltmek için yalnız bu dosyayı değiştirmeniz yeterli.
   - `bilgiMetinleri.test.ts` yazım kurallarını denetler: 2-4 cümle; ünlem, noktalı virgül, emoji, madde işareti, kalın yazı, uzun tire (— ve –) yok; "harika, kolayca,
     sizin için, güçlü, akıllı, sorunsuz, tek tıkla" vb. yok. Metni düzeltirken kural bozulursa `npm test` uyarır.
   - Bileşenler: `components/bilgi/BilgiKutusu.tsx` (düğme, kutu, başlık), `components/bilgi/useBilgiKutusu.ts`, `lib/bilgiDurumu.ts`.
2. **Derse özgü örnekler kaldırıldı** (aşağıdaki liste).
3. **Sınav Tarihi** (isteğe bağlı). Sihirbazın 1. adımında (iki sınav türünde de) ayrı bir kartta duruyor. Hesaplara girmediği için **tamamlanmış
   sınavda da düzenlenebiliyor**: salt okunur bölümün dışında, sınav düzenlemeye açılmadan değişiyor. Alan bırakılınca (ya da Enter ile) kaydediliyor,
   "Temizle" tarihi siliyor. 2000-2099 dışı reddediliyor (yalnız yazım hatası için).
   - Görünür olduğu yerler: **TF-BM-SBA-01** Analiz sayfasındaki "Sınav Tarihi" hücresi (önceden hep boştu), **analiz raporu** ekranında başlık satırı
     ve Genel Bilgiler, **analiz Excel'i** Özet sayfasında "Sınav tarihi" satırı (iki format), **Dönem Değerlendirme** ekranındaki sınav istatistikleri, **dönem Excel'i** Kurs Özeti › Sınavlar
     ("Vize (16.11.2026), Final (11.01.2027)") ve Sınav İstatistikleri'nin son sütunu "Sınav Tarihi". Girilmemişse formda boş, diğerlerinde "-".
   - Backend: `Sinav.SinavTarihi` (`date`), migration `SinavTarihi`, `PUT api/dersler/{id}/sinavlar/{tur}/tarih` (`{ "sinavTarihi": "2026-11-14" }` ya da `null`).
   - Demo verisinde BIL301 Vize 16.11.2026, Final 11.01.2027.
4. **Sizin düzeltmeleriniz (ikinci tur)**: 11 bilgi metni verdiğiniz metinlerle aynen değişti; kalan metinlerdeki noktalı virgüller virgül ya da
   noktayla değişti (test artık noktalı virgülü de denetliyor); Dönem Değerlendirme ekranındaki sınav istatistiklerinde sınav tarihi görünüyor
   ("Vize · 16.11.2026 (Çoktan Seçmeli)").

Testler: birim 632 → 643, entegrasyon 64 → 66, Vitest 79 → 148 (çoğu bilgi metni kuralları, her metin için ayrı). Build ve lint temiz. Üçüncü turun sonunda: birim 646, entegrasyon 67, Vitest 148.
Arayüz headless tarayıcıyla (masaüstü + mobil) denendi: 21 sayfanın hepsinde doğru metin, kapatılan kutu yenilemeden sonra kapalı, tamamlanmış Vize'de
tarih değişip kaydediliyor, konsol hatasız. Docker'daki sistemden indirilen resmi form ve dönem Excel'inde tarihler doğru hücrede.

## Üçüncü tur: Excel düzeltmesi, temizlik, belgeler

### 1. TF-BM-SBA-01 Liste sayfası (commit `d2e3c41`)

Sorun: "Puan" sütunu ek not kalemleri (ör. Proje %30) dahil düzeltilmiş puanı, S1..Sn ise yalnız sınav kağıdını gösteriyordu. Soru puanlarının toplamı "Puan"ı tutmuyordu.

- Liste sayfasında artık iki sütun var: **Ham Puan** (soru puanlarının toplamı) ve **Düzeltilmiş Puan**. Soru sütunları bir sağa kaydı (S1 = F sütunu).
- Başlığın altına kısa not düşülüyor. Ek not kalemi varsa: "Düzeltilmiş puan ek not kalemlerini içerir: Proje %30, Bonus (ek puan)."
  Elle düzeltilmiş puan varsa: "N öğrencinin düzeltilmiş puanı elle girildi." Bu notlardan biri varsa sonuna "S1..Sn sütunları yalnız sınav kağıdını gösterir." eklenir.
  Ek kalem ve elle düzeltme yoksa not yazılmaz.
- "Sorulara göre ort. puanlar" satırında iki puan sütununun ortalaması ayrı ayrı yazılıyor. Ham ortalama yalnız ham puanı olanlardan hesaplanıyor.
  Sınava girmemiş ama elle düzeltilmiş puanı olan öğrencinin ham puanı "-" görünüyor.
- Analiz sayfasındaki etiketler: "Ortalama, düz. puan (0–15 dahil)", "Ortalama, düz. puan (0–15 hariç)", "Standart Sapma, düz. puan".
- Değişen dosyalar: `Sds.Domain/Raporlama/SinavFormuKurali.cs` (`FormOgrencisi.HamPuan`, `SinavFormuHesabi.HamOrtalama`),
  `Sds.Application/Raporlama/SinavFormuServisi.cs` (ek kalemler ve elle düzeltme sayısı forma taşınıyor), `Sds.Infrastructure/Raporlar/SinavFormuRaporu.cs`.
- Yeni testler: `Liste_ham_ve_duzeltilmis_puani_ayri_gosterir_ek_kalemleri_aciklar`, `Analiz_sayfasi_ortalamanin_duzeltilmis_puandan_oldugunu_belirtir`
  (birim), `Resmi_form_listesi_ham_ve_duzeltilmis_puani_ayri_ek_kalemi_aciklar` (entegrasyon) ve elle hesap testinde ham ortalama.
  Sütunları kayan eski testler güncellendi. GEREKSINIMLER §9.3 buna göre düzeltildi.

### 2. Temizlik (davranış değişmedi)

Üç ayrı commit: `7b971ad` (frontend), `fe4e763` (backend kullanılmayan kod), `a4e4198` (backend biçim).

**Silinenler ve değiştirilenler**

| Ne | Neden |
|---|---|
| `frontend/src/features/admin/YakindaSayfasi.tsx` (dosya) | Aşama 1'de yönetim sayfaları için konmuş "bu bölüm eklenecek" yer tutucusu. Aşama 10'da gerçek sayfalar geldi, hiçbir yerden import edilmiyordu. |
| `SEVIYE_ACIKLAMASI` (`features/analiz/Grafikler.tsx`) | Tanımlı ama hiçbir yerde kullanılmıyordu. |
| `sinavFormatiYolu` (`features/dersler/etiketler.ts`) | Tanımlı ama kullanılmıyordu. Ters yönü (`yoldanSinavFormati`) kullanıldığı için kaldı. |
| `etkinSinavAdi` (`features/donem/donemYardimcilari.ts`) ve artık gereksiz `EtkinSinav` import'u | Tanımlı ama kullanılmıyordu. |
| `Stepper` bileşenindeki `hazir` prop'u ve "Yakında" rozeti | Sihirbazın tüm adımları hazır olduğundan rozet hiç görünmüyordu. `HAZIR_ADIM_SAYISI` adı `ADIM_SAYISI` oldu, `gecerliAdim`'in kullanılmayan üçüncü parametresi kalktı. |
| `SihirbazSayfasi.tsx` içindeki boş `<>...</>` sarmalayıcısı | Eski bir koşuldan kalmış, işlevsizdi. İçeriğin girintisi düzeldi. |
| `AkademikYil.Sonraki()` (`Sds.Domain/Dersler/AkademikYil.cs`) | Ne kodda ne testte kullanılıyordu. |
| 10 gereksiz `using` (`SinavFormuServisi.cs` ve 5 test dosyası) | Derleyici analizörü IDE0005 geçici olarak açılarak bulundu. |
| `dotnet format` (backend, migration'lar hariç) | Yalnız biçim: using sırası, dosya sonu satırı, çok satırlı başlatıcılar (18 dosya). |
| `eslint --fix` (frontend) | Değişiklik çıkmadı, biçim zaten tekdüzeydi. |

**Taranan ama temiz çıkanlar:** TODO, FIXME ve HACK yok (test verisindeki "XXX" numaraları gerçek veri). Yorum satırına alınmış eski kod,
`console.log` ve `debugger` yok. Şablondan kalan dosya (vite.svg, react.svg) yok, boş klasör yok, geçici veya debug dosyası yok.
Kullanılmayan özel üye (IDE0051/IDE0052) ve kullanılmayan parametre (IDE0060) yok.

**Dokunulmayanlar:** EF Core migration'ları, tablo ve sütun adları, API adresleri, `gercek-veri/`, demo betikleri (`demo-*.sh`), `.env`.
`tools/ornek-veri/` içinde `dotnet format` çalıştırılmadı. Elle hizalanmış ad listelerini (`Isimler.cs`) satır satır açıp `switch` bloklarını yeniden girintiliyordu,
okunurluğu bozacağı için geri alındı.

**Emin değilim, silinmedi:** Aşağıdaki Domain üyeleri uygulama kodunda çağrılmıyor, yalnız birim testlerinde kullanılıyor.
Kuralın parçası oldukları ve testlerle belgelendikleri için yerinde bıraktım. İsterseniz testleriyle birlikte kaldırılabilir.

| Üye | Dosya |
|---|---|
| `SinavFormuKurali.ZorlukAdi` | `Sds.Domain/Raporlama/SinavFormuKurali.cs` |
| `PuanYuvarlama.Gosterim` | `Sds.Domain/Sinavlar/PuanYuvarlama.cs` |
| `AnahtarMetni.OptiktenAl`, `AnahtarMetni.UzunlukUyarisi` | `Sds.Domain/Sinavlar/AnahtarMetni.cs` |
| `BenzerNumaraKurali.BenzerMi` | `Sds.Domain/Eslestirme/BenzerNumaraKurali.cs` |
| `AkademikYil.Onceki` | `Sds.Domain/Dersler/AkademikYil.cs` |
| `OgrenciNoKurali.GeciciMi` | `Sds.Domain/Ogrenciler/OgrenciNoKurali.cs` |

Frontend'de yalnız kendi dosyasında kullanılan ama `export` edilen tipler (ör. `MenuOgesi`, `GenelBilgi`) bileşen arayüzünün parçası olduğu için olduğu gibi kaldı.

### 3. Belgeler

- `docs/VERITABANI.md` (yeni): 24 tablonun sütunları, anahtarları, ilişkileri ve sayı kodları, mermaid `erDiagram`, psql ve DBeaver ile bağlanma, yedek alma.
  Bilgiler çalışan veritabanından (`information_schema`) okundu.
- `docs/NASIL-CALISIR.md` (yeni): optik okuma ve kodlama algılama, cevap anahtarı ayrıştırıcı, eşleştirme önerileri (Hamming uzaklığı 1, joker hane,
  8 karakterden uzun adlarda Levenshtein uzaklığı 1), puan ve yuvarlama, standart sapma (n−1), öğrenme çıktısı başarısı, dönem hesabı, kural snapshot'ı,
  JWT ve güvenlik damgası, giriş kilidi (5 deneme, 5 dakika) ve bir isteğin nginx'ten veritabanına yolu. Her başlıkta dosya ve fonksiyon adları var.
- `README.md`: `docs/` altındaki belgelerin listesi eklendi. Kurulum, demo hesapları ve senaryo zaten günceldi.
- `docs/GEREKSINIMLER.md` §9.3: Liste sayfası tanımı ham ve düzeltilmiş puana göre güncellendi.

## Bilgi metinleri (sayfa sayfa)

Parantez içindeki ad, `bilgiMetinleri.ts`'deki anahtardır.

1. **Giriş** (`giris`)

   Kurumsal e-posta adresiniz ve şifrenizle giriş yapın. Öğretim üyeleri ders panosuna, yöneticiler yönetim paneline yönlendirilir. Şifrenizi hatırlamıyorsanız "Şifremi unuttum" bağlantısıyla talep oluşturun, şifreniz yönetici onayından sonra sıfırlanır.

2. **Şifre Değiştirme** (`sifreDegistir`)

   İlk girişinizde ya da şifreniz sıfırlandıktan sonra sisteme devam etmeden önce yeni bir şifre belirlemeniz gerekir. Mevcut şifrenizi ve iki kez yeni şifrenizi girin. Yeni şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.

3. **Ders Panosu (Derslerim)** (`dersPanosu`)

   Seçili akademik yılda eğitmeni olduğunuz dersler burada listelenir. Sınav girişi ve raporlar için dersin kartını açın, yeni ders tanımlamak için "Yeni Ders Ekle" düğmesini kullanın. Geçmiş yılların derslerine Akademik Yıl seçiminden ulaşabilirsiniz.

4. **Ders Sayfası** (`dersSayfasi`)

   Dersin Vize, Final, Bütünleme ve Dönem Değerlendirme kartları burada yer alır. Sınav girişi, düzenleme ve analiz işlemleri kartların menüsünden yapılır. Dönem değerlendirmesi, vize ile final ya da vize ile bütünleme tamamlanmadan açılmaz.

5. **Çoktan Seçmeli · 1. Dosya Yükleme** (`coktanSecmeliDosyaYukleme`)

   Optik okuyucudan alınan .txt dosyasını ve OBİS sisteminden indirdiğiniz sınıf listesini yükleyin, iki şubeli derslerde iki liste yükleyebilirsiniz. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir. Dosyada okunamayan satırlar satır numarasıyla listelenir, bu kayıtları eşleştirme adımında kontrol edin.

6. **Çoktan Seçmeli · 2. Cevap Anahtarı** (`coktanSecmeliCevapAnahtari`)

   Her kitapçık için doğru cevapları girin. Anahtarı optik dosyasındaki bir satırdan seçebilir, şıkları tek tek işaretleyebilir ya da ABCDE şeklinde metin olarak yapıştırabilirsiniz. Birden fazla doğru şık için köşeli parantez kullanın, örneğin AB[CD]E.

7. **Çoktan Seçmeli · 3. Veri Eşleştirme** (`coktanSecmeliEslestirme`)

   Optik kayıtlar sınıf listesindeki öğrencilerle öğrenci numarasına göre eşleştirilir. Numarası tutmayan kayıtlar için önerileri kontrol edip onaylayın ya da iki listeden seçerek elle eşleştirin. Sınıf listesinde olup optik dosyasında bulunmayan öğrenciler sınava girmemiş sayılır.

8. **Çoktan Seçmeli · 4. Not Düzenleme** (`coktanSecmeliNotDuzenleme`)

   Tabloda ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi notları ya da ek puanları kalem olarak ekleyebilir, değerleri tablodan veya Excel dosyasından girebilirsiniz. Elle yapılan her puan değişikliği açıklamasıyla kaydedilir.

9. **Çoktan Seçmeli · 5. Öğrenme Çıktıları** (`coktanSecmeliOgrenmeCiktilari`)

   Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Birden fazla kitapçık varsa önce kitapçık soru eşleştirmesini kaydetmeniz gerekir. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.

10. **Açık Uçlu · 1. Sınıf Listesi** (`acikUcluSinifListesi`)

   OBİS sisteminden aldığınız sınıf listesini yükleyin, iki şubeli derslerde iki liste yükleyebilirsiniz. Listede SINAVNOTU ya da S1, S2 gibi soru puanı sütunları doluysa puanlar sonraki adımlarda dosyadan alınır. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir.

11. **Açık Uçlu · 2. Soru Sayısı** (`acikUcluSoruSayisi`)

   Sınavdaki soru sayısını ve maksimum puanı girin. Soru puanları varsayılan olarak eşit dağıtılır, isterseniz her sorunun tam puanını ayrı ayrı belirleyebilirsiniz. Elle girilen soru puanlarının toplamı maksimum puana eşit olmalıdır.

12. **Açık Uçlu · 3. Not Yükleme** (`acikUcluNotYukleme`)

   Öğrenci puanlarını bu adımda girin. Doldurduğunuz şablonu ya da ayrı bir puan dosyasını yükleyebilir, puanları tabloya tek tek de yazabilirsiniz. Öğrenme çıktısı analizi için soru bazlı puan gerekir. Yalnızca toplam puan girilirse çıktı başarısı hesaplanmaz.

13. **Açık Uçlu · 4. Not Düzenleme** (`acikUcluNotDuzenleme`)

   Tabloda önceki adımda girilen puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi notları ya da ek puanları kalem olarak ekleyebilir, değerleri tablodan veya Excel dosyasından girebilirsiniz. Elle yapılan her puan değişikliği açıklamasıyla kaydedilir.

14. **Açık Uçlu · 5. Öğrenme Çıktıları** (`acikUcluOgrenmeCiktilari`)

   Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Çıktı başarısı yalnızca soru bazlı puanı girilmiş öğrencilerden hesaplanır. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.

15. **Sınav Başarı Analiz Raporu (çoktan seçmeli)** (`sinavAnalizi`)

   Tamamlanan sınavın puan dağılımı, soru ve şık bazlı başarısı ve öğrenme çıktısı sonuçları burada gösterilir. Bir öğrencinin cevaplarını Öğrenci Performans İncelemesi bölümünden tek tek inceleyebilirsiniz. Resmi form (TF-BM-SBA-01) ve analiz Excel dosyası sağ üstteki düğmelerle indirilir.

16. **Açık Uçlu Sınav Analizi** (`acikUcluAnaliz`)

   Açık uçlu sınavın puan ve harf notu dağılımı, soru bazlı başarısı ve öğrenme çıktısı sonuçları burada gösterilir. Soru bazlı değerler yalnızca soru puanı girilmiş öğrencilerden hesaplanır. Resmi form (TF-BM-SBA-01) ve analiz Excel dosyası sağ üstteki düğmelerle indirilir.

17. **Dönem Değerlendirme** (`donemDegerlendirme`)

   Ağırlıklı ortalama, harf notu ve Geçti, Şartlı, Kaldı durumları tamamlanmış sınavlardan hesaplanır. Şartlı öğrencilerin sonucu için GANO bilgilerini tabloya girin ya da "GANO Yükle" ile dosyadan yükleyin. Yönetmelik sonradan değişirse sonuçlar değişmez, güncel kurallar için yeniden hesaplama yapın.

18. **Yönetim · Şifre Sıfırlama Talepleri** (`yonetimSifreTalepleri`)

   Kullanıcıların "Şifremi unuttum" bağlantısıyla oluşturduğu talepler bu sayfada listelenir. Onayladığınız talepte kullanıcının şifresi sayfanın altındaki kurala göre sıfırlanır ve ilk girişte yeni şifre belirlemesi istenir. Talebi gönderenin kimliğinden emin değilseniz onaylamadan önce kullanıcıyla iletişime geçin.

19. **Yönetim · Kullanıcı İşlemleri** (`yonetimKullanicilar`)

   Öğretim üyesi ekleme, yönetici yetkisi verme ve derslere eğitmen atama işlemleri buradan yapılır. Yeni kullanıcının ilk şifresi sayfadaki kurala göre oluşturulur ve ilk girişte değiştirilmesi zorunludur. Kullanıcılar silinmez, pasifleştirilir, böylece dersleri ve kayıtları korunur.

20. **Yönetim · Notlandırma Yönetmeliği** (`yonetimNotlandirma`)

   Harf notu şemalarını, sınav ağırlıklarını, geçme eşiğini ve şartlı geçme kurallarını bu sayfadan düzenlersiniz. Vize ve final ağırlıklarının toplamı yüzde 100 olmalıdır. Değişiklikler tamamlanmış sınavları ve açılmış dönem değerlendirmelerini değiştirmez, bundan sonraki hesaplamalarda kullanılır.

21. **Yönetim · Optik Form Ayarları** (`yonetimOptikForm`)

   Optik okuyucu dosyasındaki alanların satırdaki yerleri buradan tanımlanır. Konumlar 0'dan başlar ve bitiş konumu alana dahildir. Kaydetmeden önce önizlemede alanların doğru okunduğunu kontrol edin, değişiklik daha önce yüklenmiş sınavları etkilemez.

## Kaldırılan / değiştirilen örnek metinler

Tüm frontend tarandı (placeholder'lar, yardım metinleri, boş durum mesajları, örnek tablolar; backend'den gelen hata mesajları da).

| Yer | Önce | Sonra |
|---|---|---|
| Öğrenme Çıktıları adımı › "Yeni öğrenme çıktısı" alanı | `örn. Temel veri yapılarını açıklar ve uygun olanı seçer.` | `Öğrenme çıktısının açıklamasını yazın` |

Derse özgü olmadığı için **bırakılanlar**: kalem adı "Proje, Sunum, Ödev, Bonus...", "Proje", ağırlık "30"; elle düzeltme açıklaması
"Örn. itiraz: 7. sorunun cevabı düzeltildi" ve "Örn. optik kağıdı okunamadı" (sizin kararınız); kitapçık eşleştirme "örn. 6, 25, 22, 8 ...";
anahtar metni "ABCDEEDCDE..."; şema adı "örn. 2027 Yönetmeliği"; e-posta "ad.soyad@selcuk.edu.tr" ve şifre kuralı örneği (ali@selcuk.edu.tr, 12345);
sayı biçimi örnekleri (12,5 ve 2,60); Excel yükleme pencerelerindeki örnek tablolar (öğrenci no, ad, not; ders adı yok); optik form önizlemesindeki
"ÖRNEK ÖĞRENCİ" satırları. Demo verisindeki ders adları (BIL301 vb.) veri olduğu için dokunulmadı.

## Kısa test listesi

Sistem: http://localhost (Docker, yeniden derlendi). Önceki veritabanının yedeği: `../sds-yedekler/sds-20261209-141950.sql`.
Hesaplar: `hoca@selcuk.edu.tr` / `hoca10003*`, `admin@selcuk.edu.tr` / `admin10001*`.

**Bilgi kutusu**
1. Giriş sayfası: başlığın yanında "Bilgi", kutu açık. Kapatın, sayfayı yenileyin: kapalı kalmalı. Yeniden açın.
2. Hoca ile girin. Ders panosu, BIL301 ders sayfası: kutular açık, metinler sayfaya uygun.
3. BIL301 › Vize › Sınavı Düzenle: adımlar arasında gezin; her adımda farklı metin. 3. adımda kutuyu kapatın, 2. adıma dönün: 2. adımın kutusu açık
   kalmalı (durum adım bazında).
4. Final (açık uçlu) sihirbazı: beş adımın metinleri çoktan seçmeliden farklı.
5. Vize ve Final analiz sayfaları, Dönem Değerlendirme: kutular açık; Yazdır önizlemesinde kutu ve düğme görünmemeli.
6. Admin ile girin: dört yönetim sayfasında kutu var.
7. Şifre değiştirme sayfası (kullanıcı menüsü › Şifre Değiştir): kutu var.
8. Mobil genişlikte (tarayıcıyı daraltın) düğme ve kutu taşmamalı.

**Sınav tarihi**
9. BIL301 › Vize sihirbazı 1. adım: Sınav Tarihi 16.11.2026, alan tamamlanmış sınavda da değiştirilebilir. Değiştirin, alandan çıkın: "Kaydedildi".
   Sınav "Tamamlandı" kalmalı.
10. Vize analizi: başlık satırında ve Genel Bilgiler'de yeni tarih. Excel İndir › Özet: "Sınav tarihi". Resmi Form › Analiz › "Sınav Tarihi" hücresi.
11. Dönem Değerlendirme ekranı › sınav istatistikleri: "Vize · 16.11.2026". Excel İndir: Kurs Özeti › Sınavlar ve Sınav İstatistikleri › Sınav Tarihi sütunu.
12. Tarihi "Temizle" ile silin: formda hücre boş, Excel'lerde "-".
13. MAT102'de yeni bir sınav açın: 1. adımda tarih boş; girip sınavı sürdürün.

**Örnek metinler**
14. Herhangi bir sınavın 5. adımında "Yeni öğrenme çıktısı" alanının placeholder'ı: "Öğrenme çıktısının açıklamasını yazın".

## Bilinen eksikler

- Headless tarayıcı İngilizce dilde olduğu için tarih kutusunu ay/gün/yıl gösterdi; Türkçe tarayıcıda biçim gün.ay.yıl'dır (tarayıcının kendi denetimi).
- Önceki listedeki eksikler sürüyor: gerçek TF-BM-SBA-01 şablonu, yapay zeka servisi, HTTPS.

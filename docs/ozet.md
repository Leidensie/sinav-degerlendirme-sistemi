# SDS – Son düzenlemeler özeti (`son-duzenlemeler` branch'i)

Branch main'den açıldı, push edildi, **merge edilmedi**. Aşama 0–11'in özeti: `git show 3021447:docs/ozet.md`.
Ayrıntılı ilerleme: `docs/ILERLEME.md` › Son düzenlemeler.

## Yapılanlar

1. **Her sayfada bilgi kutusu.** Başlığın yanında "Bilgi" düğmesi var; kutu başlığın hemen altında açılıyor. Açık/kapalı durumu sayfa bazında
   tarayıcıda (`localStorage`, `sds.bilgi.<anahtar>`) saklanıyor, ilk açılışta açık geliyor. Sihirbazda her adımın ve iki sınav türünün kendi metni ve
   kendi durumu var. Yazdırırken kutu ve düğme görünmüyor.
   - **Metinlerin tek dosyası: `frontend/src/lib/bilgiMetinleri.ts`.** Düzeltmek için yalnız bu dosyayı değiştirmeniz yeterli.
   - `bilgiMetinleri.test.ts` yazım kurallarını denetler: 2-4 cümle; ünlem, emoji, madde işareti, kalın yazı, uzun tire (— ve –) yok; "harika, kolayca,
     sizin için, güçlü, akıllı, sorunsuz, tek tıkla" vb. yok. Metni düzeltirken kural bozulursa `npm test` uyarır.
   - Bileşenler: `components/bilgi/BilgiKutusu.tsx` (düğme, kutu, başlık), `components/bilgi/useBilgiKutusu.ts`, `lib/bilgiDurumu.ts`.
2. **Derse özgü örnekler kaldırıldı** (aşağıdaki liste).
3. **Sınav Tarihi** (isteğe bağlı). Sihirbazın 1. adımında (iki sınav türünde de) ayrı bir kartta duruyor. Hesaplara girmediği için **tamamlanmış
   sınavda da düzenlenebiliyor**: salt okunur bölümün dışında, sınav düzenlemeye açılmadan değişiyor. Alan bırakılınca (ya da Enter ile) kaydediliyor,
   "Temizle" tarihi siliyor. 2000-2099 dışı reddediliyor (yalnız yazım hatası için).
   - Görünür olduğu yerler: **TF-BM-SBA-01** Analiz sayfasındaki "Sınav Tarihi" hücresi (önceden hep boştu), **analiz raporu** ekranında başlık satırı
     ve Genel Bilgiler, **analiz Excel'i** Özet sayfasında "Sınav tarihi" satırı (iki format), **dönem Excel'i** Kurs Özeti › Sınavlar
     ("Vize (16.11.2026), Final (11.01.2027)") ve Sınav İstatistikleri'nin son sütunu "Sınav Tarihi". Girilmemişse formda boş, diğerlerinde "-".
   - Backend: `Sinav.SinavTarihi` (`date`), migration `SinavTarihi`, `PUT api/dersler/{id}/sinavlar/{tur}/tarih` (`{ "sinavTarihi": "2026-11-14" }` ya da `null`).
   - Demo verisinde BIL301 Vize 16.11.2026, Final 11.01.2027.
4. Ek düzeltme istenmedi (sizden gelecek).

Testler: birim 632 → 643, entegrasyon 64 → 66, Vitest 79 → 148 (çoğu bilgi metni kuralları, her metin için ayrı). Build ve lint temiz.
Arayüz headless tarayıcıyla (masaüstü + mobil) denendi: 21 sayfanın hepsinde doğru metin, kapatılan kutu yenilemeden sonra kapalı, tamamlanmış Vize'de
tarih değişip kaydediliyor, konsol hatasız. Docker'daki sistemden indirilen resmi form ve dönem Excel'inde tarihler doğru hücrede.

## Bilgi metinleri (sayfa sayfa)

Parantez içindeki ad, `bilgiMetinleri.ts`'deki anahtardır.

1. **Giriş** (`giris`)

   Bu sayfadan kurumsal e-posta adresiniz ve şifrenizle sisteme giriş yaparsınız. Öğretim üyeleri ders panosuna, yöneticiler yönetim paneline yönlendirilir. Şifrenizi hatırlamıyorsanız "Şifremi unuttum" bağlantısıyla talep oluşturun; şifreniz yönetici onayından sonra sıfırlanır.

2. **Şifre Değiştirme** (`sifreDegistir`)

   İlk girişinizde ya da şifreniz sıfırlandıktan sonra sisteme devam etmeden önce yeni bir şifre belirlemeniz gerekir. Mevcut şifrenizi ve iki kez yeni şifrenizi girin. Yeni şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.

3. **Ders Panosu (Derslerim)** (`dersPanosu`)

   Bu sayfada seçili akademik yılda eğitmeni olduğunuz dersler listelenir. Sınav girmek ya da raporlara ulaşmak için ilgili dersin kartını açın; yeni bir ders tanımlamak için "Yeni Ders Ekle" düğmesini kullanın. Geçmiş yılların derslerini görmek için Akademik Yıl seçimini değiştirin.

4. **Ders Sayfası** (`dersSayfasi`)

   Bu sayfada dersin Vize, Final, Bütünleme ve Dönem Değerlendirme kartları yer alır. Yeni sınav girişi, girilmiş bir sınavı düzenleme ya da analiz için ilgili kartın menüsünü kullanın. Dönem değerlendirmesi, vize ile final ya da vize ile bütünleme sınavları tamamlanmadan açılmaz.

5. **Çoktan Seçmeli · 1. Dosya Yükleme** (`coktanSecmeliDosyaYukleme`)

   Optik okuyucudan alınan .txt dosyasını ve OBİS sisteminden indirdiğiniz sınıf listesini yükleyin; iki şubeli derslerde iki liste yükleyebilirsiniz. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir. Dosyada okunamayan satırlar satır numarasıyla listelenir; bu kayıtları eşleştirme adımında kontrol edin.

6. **Çoktan Seçmeli · 2. Cevap Anahtarı** (`coktanSecmeliCevapAnahtari`)

   Her kitapçık için doğru cevapları girin. Anahtarı optik dosyasındaki bir satırdan seçebilir, şıkları tek tek işaretleyebilir ya da ABCDE şeklinde metin olarak yapıştırabilirsiniz. Birden fazla doğru şık için köşeli parantez kullanın, örneğin AB[CD]E.

7. **Çoktan Seçmeli · 3. Veri Eşleştirme** (`coktanSecmeliEslestirme`)

   Bu adımda optik kayıtları, sınıf listesindeki öğrencilerle öğrenci numarasına göre eşleştirilir. Numarası tutmayan kayıtlar için sistemin önerdiği eşleştirmeleri kontrol edip onaylayın ya da iki listeden seçerek elle eşleştirin. Sınıf listesinde olup optik dosyasında bulunmayan öğrenciler sınava girmemiş sayılır.

8. **Çoktan Seçmeli · 4. Not Düzenleme** (`coktanSecmeliNotDuzenleme`)

   Bu tabloda cevap anahtarına göre hesaplanan ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi ağırlıklı notları ya da ek puanları kalem olarak ekleyebilir, değerlerini tablodan veya Excel dosyasından girebilirsiniz. Elle yaptığınız her puan değişikliği açıklamasıyla birlikte kayıt altına alınır.

9. **Çoktan Seçmeli · 5. Öğrenme Çıktıları** (`coktanSecmeliOgrenmeCiktilari`)

   Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Birden fazla kitapçık varsa önce kitapçık soru eşleştirmesini kaydetmeniz gerekir. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.

10. **Açık Uçlu · 1. Sınıf Listesi** (`acikUcluSinifListesi`)

   OBİS sisteminden aldığınız sınıf listesini yükleyin; iki şubeli derslerde iki liste yükleyebilirsiniz. Listede SINAVNOTU ya da S1, S2 gibi soru puanı sütunları doluysa puanlar sonraki adımlarda dosyadan alınır. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir.

11. **Açık Uçlu · 2. Soru Sayısı** (`acikUcluSoruSayisi`)

   Sınavdaki soru sayısını ve maksimum puanı girin. Soru puanları varsayılan olarak eşit dağıtılır; isterseniz her sorunun tam puanını ayrı ayrı belirleyebilirsiniz. Elle girilen soru puanlarının toplamı maksimum puana eşit olmalıdır.

12. **Açık Uçlu · 3. Not Yükleme** (`acikUcluNotYukleme`)

   Öğrenci puanlarını bu adımda girin. Doldurduğunuz şablonu ya da ayrı bir puan dosyasını yükleyebilir, puanları tabloya tek tek de yazabilirsiniz. Öğrenme çıktısı analizi için soru bazlı puan gerekir; yalnızca toplam puan girilirse çıktı başarısı hesaplanmaz.

13. **Açık Uçlu · 4. Not Düzenleme** (`acikUcluNotDuzenleme`)

   Bu tabloda önceki adımda girilen ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi ağırlıklı notları ya da ek puanları kalem olarak ekleyebilir, değerlerini tablodan veya Excel dosyasından girebilirsiniz. Elle yaptığınız her puan değişikliği açıklamasıyla birlikte kayıt altına alınır.

14. **Açık Uçlu · 5. Öğrenme Çıktıları** (`acikUcluOgrenmeCiktilari`)

   Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Çıktı başarısı yalnızca soru bazlı puanı girilmiş öğrencilerden hesaplanır. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.

15. **Sınav Başarı Analiz Raporu (çoktan seçmeli)** (`sinavAnalizi`)

   Bu rapor, tamamlanan sınavın puan dağılımını, soru ve şık bazlı başarısını ve öğrenme çıktısı sonuçlarını gösterir. Öğrenci Performans İncelemesi bölümünden bir öğrencinin cevaplarını tek tek görebilirsiniz. Resmi form (TF-BM-SBA-01) ve sade analiz Excel dosyası sağ üstteki düğmelerle indirilir.

16. **Açık Uçlu Sınav Analizi** (`acikUcluAnaliz`)

   Bu rapor, açık uçlu sınavın puan ve harf notu dağılımını, soru bazlı başarısını ve öğrenme çıktısı sonuçlarını gösterir. Soru bazlı değerler yalnızca soru puanı girilmiş öğrencilerden hesaplanır. Resmi form (TF-BM-SBA-01) ve sade analiz Excel dosyası sağ üstteki düğmelerle indirilir.

17. **Dönem Değerlendirme** (`donemDegerlendirme`)

   Bu sayfa, tamamlanmış sınavlardan ağırlıklı ortalamayı, harf notlarını ve Geçti, Şartlı, Kaldı durumlarını hesaplar. Şartlı durumdaki öğrencilerin sonucunun belirlenmesi için "GANO Yükle" düğmesiyle GANO dosyasını yükleyin. Yönetmelik sonradan değişirse rapor açıldığı andaki kurallarla kalır; güncel kuralları uygulamak için yeniden hesaplama yapmanız gerekir.

18. **Yönetim · Şifre Sıfırlama Talepleri** (`yonetimSifreTalepleri`)

   Kullanıcıların "Şifremi unuttum" bağlantısıyla oluşturduğu talepler bu sayfada listelenir. Onayladığınız talepte kullanıcının şifresi sayfanın altındaki kurala göre sıfırlanır ve ilk girişte yeni şifre belirlemesi istenir. Talebi gönderenin kimliğinden emin değilseniz onaylamadan önce kullanıcıyla iletişime geçin.

19. **Yönetim · Kullanıcı İşlemleri** (`yonetimKullanicilar`)

   Bu sayfada öğretim üyesi ekleyebilir, yönetici yetkisi verip alabilir ve derslere eğitmen atayabilirsiniz. Yeni kullanıcının ilk şifresi sayfadaki kurala göre oluşturulur ve ilk girişte değiştirilmesi zorunludur. Kullanıcılar silinmez, pasifleştirilir; böylece dersleri ve kayıtları korunur.

20. **Yönetim · Notlandırma Yönetmeliği** (`yonetimNotlandirma`)

   Harf notu şemalarını, sınav ağırlıklarını, geçme eşiğini ve şartlı geçme kurallarını bu sayfadan düzenlersiniz. Vize ve final ağırlıklarının toplamı yüzde 100 olmalıdır. Değişiklikler tamamlanmış sınavları ve açılmış dönem değerlendirmelerini değiştirmez, bundan sonraki hesaplamalarda kullanılır.

21. **Yönetim · Optik Form Ayarları** (`yonetimOptikForm`)

   Optik okuyucu dosyasındaki alanların satırdaki yerlerini bu sayfadan tanımlarsınız. Konumlar 0'dan başlar ve bitiş konumu alana dahildir. Kaydetmeden önce önizlemede alanların doğru okunduğunu kontrol edin; değişiklik daha önce yüklenmiş sınavları etkilemez.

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
11. Dönem Değerlendirme › Excel İndir: Kurs Özeti › Sınavlar ve Sınav İstatistikleri › Sınav Tarihi sütunu.
12. Tarihi "Temizle" ile silin: formda hücre boş, Excel'lerde "-".
13. MAT102'de yeni bir sınav açın: 1. adımda tarih boş; girip sınavı sürdürün.

**Örnek metinler**
14. Herhangi bir sınavın 5. adımında "Yeni öğrenme çıktısı" alanının placeholder'ı: "Öğrenme çıktısının açıklamasını yazın".

## Bilinen eksikler

- Headless tarayıcı İngilizce dilde olduğu için tarih kutusunu ay/gün/yıl gösterdi; Türkçe tarayıcıda biçim gün.ay.yıl'dır (tarayıcının kendi denetimi).
- Dönem Değerlendirme ekranında sınav tarihi gösterilmiyor (yalnız dönem Excel'inde istenmişti). İsterseniz eklenebilir.
- Önceki listedeki eksikler sürüyor: gerçek TF-BM-SBA-01 şablonu, yapay zeka servisi, HTTPS.

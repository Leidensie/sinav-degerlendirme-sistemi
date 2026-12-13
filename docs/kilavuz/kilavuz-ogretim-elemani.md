# SDS Kullanım Kılavuzu – Öğretim Elemanı

Sınav Değerlendirme Sistemi (SDS) · Selçuk Üniversitesi Teknoloji Fakültesi

## 1. Bu kılavuz kimin için, ne işe yarar?

Bu kılavuz, ders veren **öğretim elemanları** içindir. Sistemi hiç kullanmamış olsanız da aşağıdaki adımları sırayla izleyerek bir sınavın notlarını hesaplayabilir, analiz raporunu hazırlayabilir ve dönem sonu notlarını çıkarabilirsiniz.

Öğretim elemanı olarak şunları yaparsınız:

- Size atanmış derslerin sınavlarını (Vize, Final, Bütünleme) sisteme girersiniz: çoktan seçmeli sınavda optik okuyucu dosyası, açık uçlu sınavda puan listesi.
- Notları düzenler, proje ve ödev gibi ek not kalemleri eklersiniz.
- Soruları öğrenme çıktılarıyla eşleştirir, **Sınav Başarı Analiz Raporu**nu ve resmi formu (TF-BM-SBA-01) alırsınız.
- Dönem sonunda ağırlıklı ortalamayı, harf notlarını ve Geçti / Şartlı / Kaldı durumlarını hesaplatırsınız.
- Raporları bölüm başkanlığına gönderirsiniz.
- Derslerinize yardımcı öğretim elemanı (araştırma görevlisi) atarsınız.

Dersleri **siz açmazsınız**: dersler bölüm başkanı tarafından tanımlanır ve size atanır. Listenizde olması gereken bir ders yoksa bölüm başkanınıza başvurun.

### İşlem sırası (özet)

1. İlk girişte şifrenizi değiştirin (2.2).
2. **Derslerim** ekranından dersi açın (3).
3. Gerekirse derse yardımcı atayın (4).
4. Vize kartından **Yeni Sınav Girişi** ile sınavı girin: 5 adımlı sihirbaz (5 ya da 6).
5. **Kaydet ve Analizi Gör** ile analiz raporunu açın, değerlendirme metnini yazın, Excel ve resmi formu indirin (7).
6. Final ya da bütünleme için 4. ve 5. adımları tekrarlayın.
7. **Dönem Değerlendirme**yi açın, sonuçları kontrol edin ve Excel'i indirin (8).
8. Raporları **Bölüme Gönder** ile bölüm başkanlığına iletin (9).

### Hazırlamanız gereken dosyalar

| Dosya | Nereden | Hangi sınav |
|---|---|---|
| Optik okuyucu dosyası (`.txt`) | Optik okuyucu çıktısı | Çoktan seçmeli |
| Sınıf listesi (`.xlsx` ya da `.xls`) | OBİS › sınıf listesi | Her iki tür (iki şube varsa iki liste) |
| Soru kitapçığı (`.pdf` ya da `.docx`), isteğe bağlı | Kendi sınav dosyanız | Çoktan seçmeli (yapay zeka ile anahtar okuma ve soru eşleştirme için) |
| Puan listesi (`.xlsx`), isteğe bağlı | Sistemin verdiği şablon ya da kendi dosyanız | Açık uçlu |
| Proje / ödev notları (`.xlsx`), isteğe bağlı | Kendi dosyanız (öğrenci no + not) | Her iki tür |

## 2. Sisteme giriş

### 2.1. Giriş ekranı

Tarayıcınızda sistemin adresini açın (adres size e-postayla iletilir). Karşınıza giriş ekranı gelir.

![Giriş ekranı](ekranlar/ortak-giris.png)

1. **E-posta** alanına kurumsal e-posta adresinizi yazın (örneğin `ad.soyad@selcuk.edu.tr`).
2. **Şifre** alanına size verilen şifreyi yazın.
3. **Giriş Yap** düğmesine basın.

Sistem sizi rolünüze göre kendi ana ekranınıza götürür. Bir kişinin birden fazla rolü olabilir (örneğin bölüm başkanı aynı zamanda ders veren bir öğretim elemanıdır). Bu durumda üst çubukta rollerin ekranları arasında geçiş düğmeleri görünür.

### 2.2. İlk giriş ve şifre değiştirme

Hesabınız yeni açıldıysa ya da şifreniz sıfırlandıysa size **geçici bir şifre** verilir. Geçici şifreyle ilk girişinizde sistem sizi doğrudan **Şifre Değiştir** ekranına götürür, şifrenizi değiştirmeden başka bir ekrana geçemezsiniz.

![İlk girişte şifre değiştirme ekranı](ekranlar/ortak-ilk-giris-sifre-degistir.png)

1. **Mevcut şifre** alanına size verilen geçici şifreyi yazın.
2. **Yeni şifre** alanına kendi belirlediğiniz şifreyi yazın.
3. **Yeni şifre (tekrar)** alanına aynı şifreyi bir kez daha yazın.
4. **Şifreyi Değiştir** düğmesine basın. Bu ekrandan çıkmak isterseniz **Çıkış Yap** düğmesini kullanabilirsiniz.

Yeni şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermeli ve geçici şifreyle aynı olmamalıdır. Şifreniz değiştikten sonra ana ekranınız açılır. Şifrenizi daha sonra da sağ üstteki adınıza tıklayıp **Şifre Değiştir** ile değiştirebilirsiniz.

### 2.3. Şifremi unuttum

Şifrenizi hatırlamıyorsanız giriş ekranındaki **Şifremi unuttum** bağlantısına tıklayın.

![Şifremi unuttum ekranı](ekranlar/ortak-sifremi-unuttum.png)

1. E-posta adresinizi yazın ve **Sıfırlama Talebi Gönder** düğmesine basın.
2. Talebiniz onaylayacak kişiye iletilir: öğretim elemanlarının ve yardımcıların talebini **bölüm başkanı**, bölüm başkanlarının talebini **Dekanlık** onaylar.
3. Talep onaylanınca onaylayan kişi size yeni bir geçici şifre iletir. Bu şifreyle girip şifrenizi yeniden belirlersiniz (bkz. 2.2).

![Talep gönderildikten sonraki ekran](ekranlar/ortak-sifremi-unuttum-sonuc.png)

Güvenlik gereği ekran, e-posta adresinin sistemde kayıtlı olup olmadığını söylemez. Uzun süre dönüş olmazsa onaylayacak kişiyle doğrudan iletişime geçin.

### 2.4. Ekranın genel düzeni

- **Üst çubuk:** solda sistemin adı (tıklayınca ana ekranınıza döner), sağda adınız ve unvanınız. Adınıza tıklayınca açılan menüden **Şifre Değiştir**, **İşlem Kayıtlarım**, **Turu Başlat** ve **Çıkış Yap** seçeneklerine (rolünüze göre) ulaşırsınız.
- **Bilgi düğmesi:** her sayfa başlığının yanındaki **Bilgi** düğmesi, o sayfanın ne işe yaradığını anlatan kısa bir açıklama kutusunu açar ya da kapatır.
- **Konum çubuğu:** sayfanın üstündeki "Sınav Değerlendirme Sistemi › Ders › Sınav" satırı nerede olduğunuzu gösterir, öğelerine tıklayarak geri dönebilirsiniz.
- **Tanıtım turu:** sisteme ilk girişinizde ekranları tanıtan kısa bir tur açılır. **İleri** ile ilerleyebilir, **Esc** tuşuyla ya da çarpıyla kapatabilirsiniz. Turu daha sonra kullanıcı menüsündeki **Turu Başlat** ile yeniden başlatabilirsiniz.

![Kullanıcı menüsü](ekranlar/ortak-kullanici-menusu.png)

![Tanıtım turu](ekranlar/ortak-tanitim-turu.png)

### 2.5. Çıkış

İşiniz bitince adınıza tıklayıp **Çıkış Yap**'ı seçin. Ortak kullanılan bilgisayarlarda tarayıcıyı kapatmadan önce mutlaka çıkış yapın.

## 3. Derslerim ve ders sayfası

### 3.1. Derslerim

Girişten sonra **Derslerim** ekranı açılır. Seçili akademik yılda eğitmeni ya da yardımcısı olduğunuz dersler, Güz ve Bahar dönemlerine ayrılmış kartlar olarak listelenir.

![Derslerim ekranı](ekranlar/hoca-derslerim.png)

- **Akademik Yıl** (sağ üst): önceki yılların derslerini görmek için yılı değiştirin.
- Bir **ders kartına** tıklayınca dersin sayfası açılır. Kartta ders kodu, adı, öğretim türü (NÖ / İÖ) ve sınıf yazar.

### 3.2. Ders sayfası

![Ders sayfası](ekranlar/hoca-ders-sayfasi.png)

Ders sayfasında dört kart vardır:

| Kart | Ne gösterir | Düğme |
|---|---|---|
| **Vize** | Sınavın durumu: girilmedi, taslak ya da tamamlandı | **Yeni Sınav Girişi** / **Kaldığınız Yerden Devam Edin** / **Analizi Gör** |
| **Final** | Aynı | Aynı |
| **Bütünleme** | Aynı | Aynı |
| **Dönem Değerlendirme** | Dönem sonu notları | **Dönem Değerlendirmesini Aç** |

Her sınav kartının sağ üstündeki **⋮** (üç nokta) menüsünde şu seçenekler bulunur:

![Sınav kartının menüsü](ekranlar/hoca-kart-menusu.png)

- **Yeni Sınav Girişi:** bu türde henüz sınav yoksa yeni sınav başlatır.
- **Sınavı Düzenle:** sihirbazı açar. Tamamlanmış sınav salt okunur açılır, değiştirmek için sihirbazdaki **Düzenlemeye Aç** düğmesine basmanız gerekir.
- **Analiz:** tamamlanmış sınavın analiz raporunu açar.
- **Sınavı Sil:** sınavı ve tüm verisini siler (onay istenir, geri alınamaz).

Sayfanın altında **Raporlar** kartı (bkz. 9) ve **Yardımcı Öğretim Elemanları** kartı (bkz. 4) yer alır.

## 4. Derse yardımcı atama

Ders sayfasının altındaki **Yardımcı Öğretim Elemanları** kartında:

1. **Yardımcı ekle** listesinden bölümünüzdeki bir yardımcıyı seçin.
2. **Ata** düğmesine basın.

Yardımcı, yalnız atandığı derste sınav girişi, puanlama, eşleştirme ve rapor işlemlerini yapabilir. Yardımcı başka yardımcı atayamaz ve raporu bölüme gönderemez. Yetkiyi kaldırmak için yardımcının satırındaki **Yetkiyi Kaldır**'a basın. Listede kimse görünmüyorsa bölümünüzde yardımcı rolünde hesap yoktur. Hesap açması için bölüm başkanınıza başvurun.

## 5. Çoktan seçmeli sınav girişi (5 adım)

Ders sayfasında ilgili kartın (örneğin **Vize**) **Yeni Sınav Girişi** düğmesine basın. Açılan pencerede **Çoktan Seçmeli**'yi seçin.

![Sınav türü seçimi](ekranlar/hoca-yeni-sinav-girisi.png)

Sihirbaz açılır. Üstteki adım çubuğu (Dosya Yükleme › Cevap Anahtarı › Veri Eşleştirme › Not Düzenleme › Öğrenme Çıktıları) nerede olduğunuzu gösterir. Tamamlanmış adımlar yeşil tikle işaretlenir ve tıklanarak geri dönülebilir. Bir adım tamamlanmadan sonrakine geçilmez.

**Önemli:** sihirbazda yaptığınız her değişiklik sunucuya **otomatik kaydedilir** (başlığın altında "Taslak, her değişiklik sunucuya kaydedilir" yazar). Tarayıcıyı kapatsanız da kaldığınız adımdan devam edersiniz.

Sihirbazın altındaki düğmeler:

| Düğme | Görevi |
|---|---|
| **← Geri** | Önceki adıma döner (veri kaybolmaz). |
| **İleri →** | Adımı kaydedip sonrakine geçer. Eksik varsa düğme pasiftir ve "İleri için tamamlanması gerekenler" kutusu eksikleri listeler. |
| **Sıfırla** | Yalnız o adımda girilenleri temizler (onay istenir). |
| **Sınavı Sil** (sağ üst) | Sınavı tamamen siler. |

### 5.1. Adım 1 – Dosya Yükleme

![Adım 1: boş](ekranlar/hoca-cs-adim1-bos.png)

1. **Sınav Tarihi** (isteğe bağlı): girilirse resmi formda, analiz raporunda ve dönem Excel'inde görünür. Sonradan da değiştirilebilir.
2. **Optik Dosyası (.txt):** optik okuyucunun ürettiği `.txt` dosyasını kutuya sürükleyin ya da kutuya tıklayıp seçin.
3. **Sınıf Listesi (.xlsx):** OBİS'ten indirdiğiniz sınıf listesini yükleyin. Ders iki şubeliyse **İkinci Şubenin Listesini Ekle** ile ikinci listeyi de ekleyin.

![Adım 1: dosyalar yüklendi](ekranlar/hoca-cs-adim1-yuklendi.png)

Dosyalar okununca öğrenci sayısı, cevap anahtarı satırları ve soru sayısı gösterilir. Sarı kutudaki **uyarılar** (örneğin numarası boş ya da okunamayan kayıtlar) satır numarasıyla listelenir. Bunlar engel değildir, 3. adımda eşleştirilir. Yanlış dosya yüklediyseniz **Kaldır** ile kaldırıp yenisini yükleyin.

**Sınıf Listesi Formatı Nasıl Olmalı?** bağlantısı, listenin hangi sütunları içermesi gerektiğini gösterir. Optik alanların satırdaki yerleri Dekanlık tarafından tanımlanır. **Alan konumlarını göster** ile hangi ayarın kullanıldığını görebilirsiniz.

**İleri →** ile 2. adıma geçin.

### 5.2. Adım 2 – Cevap Anahtarı

![Adım 2: cevap anahtarı](ekranlar/hoca-cs-adim2-taslak.png)

Üst bölümde sınavın genel bilgileri vardır:

- **Maksimum Puan:** sınavın tam puanı (genellikle 100).
- **Kitapçık Sayısı:** A, B, C, D kitapçıkları. Optik dosyada cevap anahtarı satırları varsa sayı kendiliğinden gelir.
- **Soru Sayısı.**
- **Puanları Dinamik Dağıt:** açıkken maksimum puan sorulara eşit dağıtılır (100 / 25 = her soru 4 puan). Kapatırsanız her sorunun puanını ayrı girersiniz.
- **Birden fazla şıkkı doğru kabul et:** iptal edilen ya da iki doğru cevabı olan sorular için açın.

Optik dosyasında öğrenci numarası `000000000` olan **cevap anahtarı satırları** varsa anahtarlar otomatik doldurulur (kartta "Optikten: 1. satır" yazar). Bu satırlar öğrenci sayılmaz. Anahtarı değiştirmek ya da elle girmek için kitapçığın **Düzenle** düğmesine basın. Dört giriş yolu vardır:

![Anahtar giriş yolları](ekranlar/hoca-cs-anahtar-duzenle.png)

1. **Optikten Seç:** optik dosyadaki satırlar listelenir, cevap anahtarının bulunduğu satırın **Seç** düğmesine basın.
2. **Şık Şık İşaretle:** her soru için doğru şıkkı tıklayarak işaretleyin.

   ![Şık şık işaretleme](ekranlar/hoca-cs-anahtar-sik.png)

3. **Metin Olarak Yapıştır:** anahtarı `ABCDEEDCDE...` biçiminde yapıştırın. Birden fazla doğru şık için köşeli parantez kullanın, örneğin `AB[CD]E` (3. soruda C ve D doğru).
4. **Soru Kitapçığından (Yapay Zeka):** soru kitapçığınızı (PDF ya da DOCX, en fazla 15 MB) seçip **Kitapçığı Oku**'ya basın. Yapay zeka soruları, şıkları ve kitapçıkta işaretliyse doğru cevapları okur. Sonuç bir önizleme tablosunda gösterilir. Kontrol edip düzeltin, **onaylamadan anahtara hiçbir şey aktarılmaz**. Öğrenci bilgisi yapay zekaya gönderilmez.

   ![Yapay zekayla kitapçık okuma](ekranlar/hoca-cs-anahtar-yapay-zeka.png)

Her kitapçığın kartında "25/25 soru" gibi bir sayaç vardır. Tüm kitapçıkların anahtarı tamamlanınca **İleri →** etkinleşir.

### 5.3. Adım 3 – Veri Eşleştirme

![Adım 3: veri eşleştirme](ekranlar/hoca-cs-adim3.png)

Optik kayıtlar sınıf listesindeki öğrencilerle **öğrenci numarasına göre** otomatik eşleştirilir. Üstteki sayaçlar: Optik kaydı, Sınıf listesi, Eşleşen, Öneri, Eşleşmemiş optik, Girmedi sayılacak.

- **Bekleyen Eşleştirmeler:** numarası boş (`BOS-01`) ya da hatalı okunmuş kayıtlar için sistem numara ve ad benzerliğine göre **Öneri** sunar. Öneriler bu listede bekler ve **İleri →** dediğinizde kaydedilir. Yanlış bir öneriyi **Geri Al** ile listeden çıkarın.
- **Elle eşleştirme:** soldaki **Optik Verisi** listesinden bir kayıt ve sağdaki **Sınıf Listesi**nden bir öğrenci seçip **Seçili Kayıtları Eşleştir**'e basın. Arama kutularıyla numara ya da ada göre süzebilirsiniz.
- **Seçilenleri Göz Ardı Et:** sınavla ilgisi olmayan (örneğin başka şubenin) optik kaydını dışarıda bırakır.
- **Renk Kodları:** satırların solundaki renkli çizginin anlamını gösterir (Eşleşti, Öneri var, Eşleşmedi…).

Sınıf listesinde olup optik dosyada bulunmayan öğrenciler **sınava girmedi** sayılır ve istatistiklere katılmaz. **İleri →** dediğinizde eşleştirme kaydedilir.

### 5.4. Adım 4 – Not Düzenleme

![Adım 4: not düzenleme](ekranlar/hoca-cs-adim4.png)

Üstte özet istatistikler (Toplam / Giren, Ortalama, Medyan, Std. Sapma, En Yüksek, En Düşük), altta öğrenci tablosu bulunur: Öğrenci No, Ad Soyad, Ham Puan, ek not kalemleri, Düzeltilmiş Puan ve Harf Notu.

| Düğme | Görevi |
|---|---|
| **+ Not Kalemi Ekle** | Proje, ödev, sunum gibi bir not kalemi ekler. Kalem iki türlü olabilir: **ek puan** (puana eklenir) ya da **ağırlıklı not** (örneğin Proje %30: düzeltilmiş puan = ham puan × %70 + proje × %30). |
| **Excel'den Not Yükle** | Kalem değerlerini bir Excel dosyasından okur. Öğrenci numarası sütununu ve değer sütununu seçersiniz. |
| **Şablon İndir** | Değerleri doldurmanız için öğrenci listeli boş Excel şablonunu indirir. |
| **Seçililere Aynı Değer** | Tablodan işaretlediğiniz öğrencilere aynı değeri yazar (örneğin herkese 5 ek puan). |
| **Excel'e Aktar** | Tabloyu Excel olarak indirir. |
| **Düzelt** (satır sonunda) | Öğrencinin puanını elle değiştirir. Bir **açıklama** yazmanız zorunludur (örneğin "itiraz: 7. sorunun cevabı düzeltildi"). Her düzeltme açıklamasıyla kaydedilir ve geçmişi görülebilir. |

Sütun başlıklarına tıklayarak sıralayabilir, arama kutusuyla öğrenci bulabilirsiniz. Kalemin adına tıklayıp düzenleyebilir ya da silebilirsiniz. Değişiklikler hemen kaydedilir. İşiniz bitince **Notları Kaydet** ile adımı tamamlayın, ardından **İleri →**'ye basın. Sonradan değişiklik yaparsanız yeniden **Notları Kaydet**'e basmanız gerekir.

### 5.5. Adım 5 – Öğrenme Çıktıları

![Adım 5: öğrenme çıktıları](ekranlar/hoca-cs-adim5.png)

1. **Kitapçık soru eşleştirmesi** (birden fazla kitapçık varsa zorunlu): B, C, D kitapçıklarındaki her sorunun A kitapçığındaki karşılığını girin. İsterseniz şık eşlemesini de girin (B kitapçığında şıklar karışıksa). Soru kitapçıklarını 2. adımda yapay zekaya okuttuysanız, metinleri birebir aynı olan sorular otomatik eşlenir, kalanlar için yapay zeka öneri verir. Eşleştirmeyi kaydedince "Kitapçık soru eşleştirmesi kaydedildi" yazar, analizler A kitapçığının soru numarasına göre yapılır.
2. **Öğrenme çıktılarını ekleyin:** **Yeni öğrenme çıktısı** kutusuna çıktının açıklamasını yazıp **Öğrenme Çıktısı Ekle**'ye basın. Ya da:
   - **Öğrenme Çıktılarını Getir:** bu ders için daha önce tanımlanmış (bölümün Bologna aktarımıyla gelen ya da önceki sınavlarda yazılan) çıktıları listeden seçerek ekler.
   - **Önceki Sınavdan Kopyala:** başka bir sınavın çıktılarını ve soru eşleştirmesini kopyalar.
3. **Matrisi doldurun:** her çıktının satırında, o çıktıyı ölçen soruların kutusunu işaretleyin. Bir soru birden fazla çıktıya bağlanabilir. Satırdaki **Tüm sorular** hepsini işaretler, **Satırı temizle** temizler, **Düzenle** çıktının metnini değiştirir, **↑ ↓** sırayı değiştirir, **Sil** çıktıyı kaldırır. En alttaki **Bağlı çıktı sayısı** satırı her sorunun kaç çıktıya bağlandığını gösterir.
4. **Soruları Yapay Zekayla Eşleştir** (isteğe bağlı): soru metinleri yüklendiyse yapay zeka her soru için uygun çıktıyı gerekçesiyle önerir. Önerileri işaretleyip **Matrise Ekle** ile aktarırsınız. Siz kaydedene kadar öneriler geçerli olmaz.
5. **Kaydet ve Analizi Gör →:** sınav **tamamlanır** ve analiz raporu açılır. Sınavı tamamlamadan çıkmak isterseniz **Taslağı Kaydet**'e basın.

## 6. Açık uçlu sınav girişi (5 adım)

**Yeni Sınav Girişi** penceresinde **Açık Uçlu**'yu seçin. Adımlar: Sınıf Listesi › Soru Sayısı › Not Yükleme › Not Düzenleme › Öğrenme Çıktıları. 4. ve 5. adım çoktan seçmelidekiyle aynıdır (5.4 ve 5.5).

### 6.1. Adım 1 – Sınıf Listesi

![Açık uçlu adım 1](ekranlar/hoca-au-adim1.png)

OBİS sınıf listesini yükleyin (iki şube varsa iki liste). Listede **SINAVNOTU** ya da **S1, S2, …** gibi soru puanı sütunları doluysa puanlar sonraki adımlarda doğrudan dosyadan alınır. Sınav tarihi isteğe bağlıdır.

### 6.2. Adım 2 – Soru Sayısı

![Açık uçlu adım 2](ekranlar/hoca-au-adim2.png)

Soru sayısını ve maksimum puanı girin. Puanlar varsayılan olarak eşit dağıtılır. İsterseniz her sorunun tam puanını ayrı ayrı yazın, toplam maksimum puana eşit olmalıdır.

### 6.3. Adım 3 – Not Yükleme

![Açık uçlu adım 3](ekranlar/hoca-au-adim3.png)

Puanları üç yoldan biriyle girin:

- **Şablon İndir** ile sistemin hazırladığı öğrenci listeli şablonu indirip doldurun ve geri yükleyin.
- Kendi puan dosyanızı yükleyin ve puan sütun(lar)ını seçin.
- Puanları tabloya tek tek yazın.

**Öğrenme çıktısı analizi için soru bazlı puan gerekir.** Yalnız toplam puan girerseniz notlar hesaplanır, ancak çıktı başarısı hesaplanamaz. Tabloda boş bırakılan öğrenci "girmedi" sayılır.

### 6.4. Adım 4 ve 5

Not Düzenleme (5.4) ve Öğrenme Çıktıları (5.5) ile aynıdır. Açık uçlu sınavda kitapçık eşleştirmesi yoktur.

![Açık uçlu adım 5](ekranlar/hoca-au-adim5.png)

## 7. Sınav Başarı Analiz Raporu

5. adımda **Kaydet ve Analizi Gör**'e bastığınızda ya da ders sayfasındaki kartta **Analizi Gör**'e bastığınızda rapor açılır.

![Analiz raporu](ekranlar/hoca-analiz.png)

Üstteki düğmeler:

| Düğme | Görevi |
|---|---|
| **← Derse Geri Dön** | Ders sayfasına döner. |
| **Sınavı Düzenle** | Sihirbazı açar. |
| **Yazdır** | Raporu yazıcıya ya da PDF'e gönderir (tarayıcının yazdırma penceresi). |
| **Excel İndir** | Analizin Excel dosyasını indirir. |
| **Resmi Form (TF-BM-SBA-01)** | Fakültenin resmi sınav başarı analiz formunu Excel olarak indirir (Analiz, Liste ve İOK Kağıt sayfaları). |

Rapordaki bölümler: özet kartlar (öğrenci sayısı, ortalama, başarı oranı, medyan, standart sapma, en düşük ve en yüksek), Genel Bilgiler, Puan Dağılımı ve Harf Notu Dağılımı grafikleri (çubuğa tıklayınca liste o harfe süzülür), Soru Bazlı Başarı Analizi, Şık Bazlı Seçenek Dağılımı, Öğrenme Çıktıları Başarısı, **Öğrenci Performans İncelemesi** (bir öğrencinin cevaplarını soru soru gösterir), **İyi / Orta / Kötü Kağıtlar** ve **Sınavın Değerlendirmesi**.

**Sınavın Değerlendirmesi** bölümüne sınavla ilgili yorumunuzu yazın ve kaydedin. Bu metin resmi forma aktarılır. **Yapay Zekayla Taslak Üret** düğmesi, rapordaki toplu sonuçlardan (öğrenci bilgisi gönderilmeden) bir değerlendirme taslağı hazırlar. Taslak yalnız sizin onayınızla kaydedilir, kontrol edip düzenleyin.

Açık uçlu sınavın raporu aynı düzendedir. Şık dağılımı yoktur, soru bazlı değerler yalnız soru puanı girilmiş öğrencilerden hesaplanır.

![Açık uçlu sınav analizi](ekranlar/hoca-analiz-acik-uclu.png)

### Tamamlanmış sınavı değiştirmek

Tamamlanmış sınavın sihirbazı **salt okunur** açılır. Değişiklik yapmak için sihirbazdaki yeşil kutuda **Düzenlemeye Aç**'a basın. Sınav taslağa döner, analiz raporu ve bölüme gönderilmiş rapor yeniden **Kaydet ve Analizi Gör** diyene kadar kapanır.

## 8. Dönem Değerlendirme

Vize ile final (ya da vize ile bütünleme) tamamlanınca ders sayfasındaki **Dönem Değerlendirmesini Aç** etkinleşir.

![Dönem değerlendirme](ekranlar/hoca-donem-degerlendirme.png)

- **Kurallar satırı:** hesapta kullanılan ağırlıklar (örneğin Vize %40, Final %60), geçme notu, şartlı harf (DC) ve hangi notlandırma şemasının kullanıldığı yazar. Bu kurallar Dekanlığın tanımladığı yönetmelikten **hesap anında kopyalanır**. Yönetmelik sonradan değişirse sonuçlarınız değişmez. Güncel kuralları uygulatmak için **Yeniden hesapla**'ya basın.
- **Özet kartlar:** toplam öğrenci, ağırlıklı ortalama, başarı oranı, sınav ağırlıkları.
- **Grafikler:** sınav ortalamaları karşılaştırması, dönem başarı özeti (Geçti / Şartlı / Kaldı), ağırlıklı puan ve harf notu dağılımları, dönem öğrenme çıktıları.
- **Öğrenci tablosu:** her öğrencinin sınav notları, ağırlıklı ortalaması, harf notu ve durumu. **Durum** ve **Harf** süzgeçleriyle liste daraltılabilir.
- Düğmeler: **Vize** / **Final** (o sınavın analizine gider), **Yazdır**, **Excel İndir** (dönem Excel'i: 4 sayfa).

Bütünlemeye giren öğrencide bütünleme notu finalin yerine geçer. Hiçbir sınava girmeyen öğrenci "Sınavlara girmedi" olarak gösterilir ve başarı oranına katılmaz.

## 9. Raporları bölüm başkanlığına gönderme

Ders sayfasındaki **Raporlar** kartında sınav analizleri ve dönem değerlendirmesi listelenir. Durumlar: **Taslak** (gönderilmedi), **Gönderildi**, **Revizyon istendi**.

1. Raporun satırındaki **Bölüme Gönder**'e basın.
2. Açılan pencerede **Raporu Gönder** ile onaylayın.

![Bölüme gönderme](ekranlar/hoca-bolume-gonder.png)

![Gönderilmiş rapor](ekranlar/hoca-raporlar-gonderildi.png)

Bölüm başkanı raporda düzeltilmesi gereken bir şey görürse **revizyon ister**. Bu durumda kartta "Revizyon istendi:" ve başkanın açıklaması görünür. Düzeltmeyi yapıp raporu yeniden gönderin. Gönderdikten sonra sınavda değişiklik yaparsanız rapor kendiliğinden taslağa döner ve yeniden gönderilmesi gerekir.

## 10. İşlem Kayıtlarım

Kullanıcı menüsündeki **İşlem Kayıtlarım** ekranında yaptığınız işlemler (sınav girişi, puan düzeltme, rapor gönderme…) tarih ve ayrıntısıyla listelenir. Tarih aralığı, işlem türü ve ders süzgeçleri vardır. Liste Excel olarak indirilebilir. Kayıtlar değiştirilemez ve silinmez.

![İşlem kayıtlarım](ekranlar/hoca-islem-kayitlarim.png)

## 11. Dikkat edilecekler

- **Doğru dönemi seçin:** Derslerim ekranında akademik yıl yanlışsa dersiniz görünmez.
- **Cevap anahtarı satırları:** optik okuyucuda cevap anahtarını öğrenci numarası `000000000` olan bir kağıda işaretletirseniz anahtar otomatik gelir.
- **Kitapçık eşleştirmesi:** birden fazla kitapçıklı sınavda 5. adımdaki kitapçık soru eşleştirmesi yapılmadan öğrenme çıktısı analizi doğru çıkmaz.
- **Açık uçlu sınavda soru bazlı puan:** yalnız toplam puan girerseniz öğrenme çıktısı başarısı hesaplanamaz.
- **Elle düzeltme açıklaması:** her puan değişikliği gerekçesiyle kayda geçer. Açıklamayı anlaşılır yazın.
- **Yapay zeka önerileri:** yapay zekanın okuduğu anahtarı ve önerdiği eşleştirmeleri mutlaka kontrol edin, onaylamadan hiçbir şey kaydedilmez.
- **Tamamlanmış sınavı düzenlemek** raporu taslağa döndürür. Bölüme gönderdiyseniz yeniden göndermeyi unutmayın.
- **Arşivlenmiş dönem** salt okunurdur, o dönemin sınavlarında değişiklik yapılamaz.

## 12. Olası hata mesajları ve çözümleri

| Mesaj | Anlamı / çözüm |
|---|---|
| E-posta veya şifre hatalı. | E-postayı ve şifreyi kontrol edin (büyük/küçük harf duyarlıdır). Hatırlamıyorsanız **Şifremi unuttum**. |
| Hesabınız pasif durumda… | Hesabınız pasifleştirilmiş. Bölüm başkanınıza başvurun. |
| Mevcut şifre hatalı. / Yeni şifre mevcut şifreyle aynı olamaz. | Şifre değiştirirken geçici şifreyi doğru girin, yeni şifre farklı olmalı. |
| Oturum geçersiz. Lütfen yeniden giriş yapın. | Oturum süreniz doldu. Yeniden giriş yapın, sihirbazdaki veriler kaybolmaz. |
| Ders bulunamadı ya da bu derse erişim yetkiniz yok. | Ders size atanmamış. Bölüm başkanınıza başvurun. |
| Bu türde sınav zaten var. | Bu derste aynı türde (örneğin Vize) sınav açılmış. Kartın menüsünden **Sınavı Düzenle**'yi kullanın. |
| Optik dosyasında okunabilir kayıt yok. / Optik form ayarlarını kontrol edin. | Dosya optik okuyucu çıktısı değil ya da biçimi farklı. Doğru dosyayı yüklediğinizden emin olun, sorun sürerse Dekanlığa (optik form ayarları) bildirin. |
| Dosya okunamadı. Lütfen .xlsx veya .xls biçiminde bir Excel dosyası yükleyin. | Sınıf listesi Excel değil ya da bozuk. OBİS'ten yeniden indirin. |
| Sınıf listesinde okunabilir öğrenci yok. | Listede öğrenci numarası ve ad sütunları bulunamadı. **Sınıf Listesi Formatı Nasıl Olmalı?** açıklamasına bakın. |
| Cevap anahtarı girilmedi. / Kitapçık anahtarları eksik. | Tüm kitapçıkların anahtarını tamamlayın (kartta 25/25 görünmeli). |
| Soru kitapçığı PDF ya da DOCX olmalıdır. | Kitapçığı PDF ya da Word (.docx) olarak kaydedin. |
| Kitapçıkta soru bulunamadı… | Yüklenen dosya soru kitapçığı değil ya da taranmış resim. Anahtarı elle girin. |
| Yapay zeka servisi yapılandırılmadı… | Yapay zeka bu kurulumda kapalı. Adımı elle tamamlayın. |
| Listede puan sütunu (SINAVNOTU ya da S1..Sn) bulunamadı… | Açık uçlu sınavda puanları 3. adımda yükleyin (şablonu oradan indirebilirsiniz). |
| Sınav girişi tamamlanmadan analiz raporu gönderilemez. | Önce 5. adımda **Kaydet ve Analizi Gör**'e basın. |
| Dersin dönemi arşivlenmiş; kayıtlar salt okunur. | Arşivlenmiş dönemde değişiklik yapılamaz. |

# SDS – Sonuç özeti (Aşama 0–11)

Planın ikinci yarısı (Aşama 8–11) onay beklemeden sırayla yapıldı. Her aşama kendi branch'inde geliştirildi, PR'la CI'dan geçti ve main'e merge edildi.
Ayrıntılı ilerleme: `docs/ILERLEME.md`. Kararlar GEREKSINIMLER'in ilgili bölümlerine de işlendi.
Önceki özetler git geçmişinde: Aşama 8 için `git show b253fe5:docs/ozet.md`, daha öncesi için `git show 5e15eda:docs/ozet.md`.

## Durum
| Aşama | PR | Durum |
|---|---|---|
| 0. Kurulum ve iskelet | #1 | ✅ |
| 1. Kimlik ve roller | #2 | ✅ |
| 2. Örnek veri + dosya okuyucular | #3 | ✅ |
| 3. Dersler | #4 | ✅ |
| 4. Çoktan seçmeli sihirbaz 1–3 | #5 | ✅ |
| 5. Puanlama + not düzenleme | #6 | ✅ |
| 6. Öğrenme çıktıları + analiz raporu | #7 | ✅ |
| Ara iş: gerçek veri uyarlaması | #8 | ✅ |
| 7. Açık uçlu sihirbaz ve analiz | #9 | ✅ |
| 8. Dönem değerlendirme | #10 | ✅ |
| 9. Excel raporları (TF-BM-SBA-01, dönem Excel'i) | #11 | ✅ |
| 10. Yönetim paneli | #12 | ✅ |
| 11. Yapay zeka yer tutucusu, Docker, README | #13 | ✅ |

## Son kontrol sonuçları
| Kontrol | Sonuç |
|---|---|
| `dotnet build` | ✅ 0 uyarı (uyarılar hata sayılıyor), 0 hata |
| Birim testleri | ✅ 632/632 |
| Entegrasyon testleri (Testcontainers + PostgreSQL) | ✅ 64/64 |
| `npm run lint` / Vitest / `npm run build` | ✅ temiz / 79/79 / ✅ |
| GitHub Actions (backend, frontend, Docker duman testi) | ✅ her PR'da yeşil |
| `docker compose up --build` | ✅ db + api + web, http://localhost |
| Arayüz (headless tarayıcı) | ✅ analiz, resmi form ve dönem Excel'i indirme, yönetim sayfaları, yapay zeka kartı; konsol hatasız |

## Aşamaların özeti
- **0 – İskelet**: .NET 8 katmanlı çözüm (Domain / Application / Infrastructure / Api + testler), Vite + React + TS strict, Postgres compose, CI.
- **1 – Kimlik**: JWT giriş, roller (Admin, Öğretim Üyesi, ikisi birlikte), ilk girişte şifre değiştirme, şifremi unuttum → yönetici onayı,
  giriş kilidi, güvenlik damgası, demo hesapları.
- **2 – Dosyalar**: optik parser (konumlar ayardan, UTF-8/Windows-1254, boş ve okunamayan numara), sınıf listesi ve puan listesi okuyucuları, sahte veri üretici.
- **3 – Dersler**: akademik yıl/dönem, ders panosu, yeni ders, ders sayfası (4 kart), eğitmen yetkisi (`DersErisimHandler`).
- **4 – Çoktan seçmeli 1–3**: dosya yükleme, cevap anahtarı (elle / optikten / yapıştır; çoklu kitapçık, dinamik puan, çoklu doğru), eşleştirme
  (otomatik, benzer numara, okunamayan hane, ad benzerliği önerileri).
- **5 – Not düzenleme**: ham puan, adlı ek not kalemleri (ek puan / ağırlıklı not, Excel'den), elle düzeltme (geçmişli), özet istatistik, Excel.
- **6 – Öğrenme çıktıları + analiz**: kalıcı kimlikli çıktı kataloğu, kitapçık soru eşleştirme, çıktı başarısı, analiz raporu (grafikler, şık dağılımı, öğrenci incelemesi, yazdır).
- **Ara iş – Gerçek veri**: optik varsayılanı gerçek düzene çekildi, anahtar satırı tanıma, okunamayan hane önerisi, gerçek biçimde örnek veri, demo betikleri.
- **7 – Açık uçlu**: sınıf listesi → soru yapısı → puan yükleme/elle giriş → ortak not düzenleme ve çıktı adımları; açık uçlu analiz.
- **8 – Dönem değerlendirme**: ağırlıklı ortalama, bütünleme kuralı, harf notu, Geçti/Şartlı/Kaldı + GANO, süzgeçli liste, kural snapshot'ı ve "yeniden hesapla".
- **9 – Excel raporları**: TF-BM-SBA-01 (Analiz / Liste / İOK Kağıt; yerel Excel grafikleri, formülsüz), dönem Excel'i (4 sayfa).
- **10 – Yönetim paneli**: kullanıcı işlemleri, ders eğitmenleri, notlandırma yönetmeliği (çoklu şema, sürüm, geçme eşiği birleştirmesi), optik form ayarları (renkli canlı önizleme).
- **11 – Paketleme**: `docker compose up --build` ile tam sistem, "Yapay Zeka Yorumu" (Yakında) kartı, README, CI'da Docker duman testi.

## Kararlarım
Aşama 0–7'nin kararları kullanıcıyla netleşti ve `ILERLEME.md` ile GEREKSINIMLER'de duruyor. Aşağıdakiler bu oturumda (Aşama 8–11) GEREKSINIMLER'deki
varsayılanlarla benim verdiğim kararlar; itiraz ettiğiniz olursa değiştiririm.

### Aşama 8 – Dönem değerlendirme
1. Harf süzgeci (grafikteki çubuk ya da düğme), grafikle tutarlı olsun diye yalnız sınavlara girenleri gösterir.
2. Taslak (tamamlanmamış) sınav dönem hesabına katılmaz; raporda "… sınavı tamamlanmadığı için katılmadı" uyarısı çıkar.
3. Not düzenleme tablosunun Harf sütunu: taslak sınavda güncel şema, tamamlanınca şema donar; yeniden tamamlanan sınava o anki şema kopyalanır.
4. Dönem çıktı başarısı: her öğrencide vize ve etkin sınavın çıktı başarısı 40/60 ağırlıkla birleşir; çıktının olmadığı sınavın ağırlığı diğerine geçer;
   sınıf değeri öğrenci değerlerinin ortalaması.
5. Maks. puanı 100 olmayan sınav dönem hesabında 100'e ölçeklenir.

### Aşama 9 – Excel raporları
1. `gercek-veri/` altında TF-BM-SBA-01 şablonu **yok**; form GEREKSINIMLER §9.3'teki tarife göre üretildi. Şablon gelince yalnız `SinavFormuRaporu` değişir.
2. Resmi form **iki sınav formatında da** üretilir. Analiz sayfasında sade "Excel İndir" kalır, yanına "Resmi Form (TF-BM-SBA-01)" eklendi.
3. **Sınav tarihi** sistemde tutulmuyor → hücre boş (elle doldurulur). Revizyon Tarihi "-", Revizyon No "00", Sayfa No "1".
4. **Grup sayısı** = kitapçık sayısı (açık uçluda 1).
5. **Puan aralıkları** 100 üzerinden (maks. puan farklıysa ölçeklenir); yüzde = aralıktaki öğrenci / sınava giren. Ortalama ve std. sapma sınavın kendi ölçeğinde.
   "0–15 hariç" ortalama, 100 üzerinden 0–15 aralığına düşenleri dışarıda bırakır.
6. **Soru ortalaması, zorluk ve İyi/Orta/Kötü kağıt** yalnız soru bazlı verisi olan öğrencilerden (elle puan girilen ya da yalnız toplamı olan katılmaz; formda not düşülür).
   Zorluk: çoktan seçmelide doğru oranı, açık uçluda ortalama / tam puan.
7. **Orta kağıt** = sınıf ortalamasına en yakın puan; her üç seçimde eşitlikte küçük öğrenci numarası.
8. **`#DEĞER!` hatası**: hiçbir hücrede formül yok; İOK başlıkları "İyi Kağıt (92 puan)" gibi hesaplanmış metin. Testle doğrulanıyor.
9. Soru–çıktı matrisi 20 soruluk bloklara bölünür (25+ soruda da A4'e sığsın). Çıktı listesinde her çıktının başarısı ve ulaşan oranı da yazılır.
10. Grafikler **yerel Excel grafiği** (hücrelere bağlı, düzenlenebilir), resim değil.
11. Liste sayfasında girmeyenler dahil herkes ("Girmedi").
12. **Dönem Excel'i**: sınav harfleri dönem kaydındaki snapshot şemasıyla; Öğrenci Puanları'nda etkin sınav, ağırlıklı, harf, durum, GANO ve not sütunları da var.

### Aşama 10 – Yönetim paneli
1. **Geçme eşiği birleştirmesi**: tek kaynak notlandırma yönetmeliği; analiz kuralları geçme eşiğini oradan okur, çıktı eşiği ayrı değer olarak aynı sayfada.
   Migration gerekmedi, eski snapshot'lar aynen kalır.
2. **Çoklu harf şeması**: ayrı bir ayar listesinde; etkin olan yönetmelikte. Alt sınırı değişen şema sürüm +1. Kullanılan şema silinemez.
3. **Yeni kullanıcı** öğretim üyesi olarak eklenir (+ isteğe bağlı yönetici); ilk şifre = şifre sıfırlama kuralı, ilk girişte zorunlu değişiklik.
   Şifre yalnız ekleme yanıtında bir kez gösterilir.
4. **Silme yok, pasifleştirme var** (sınav kayıtları eğitmenine bağlı kalsın diye). Pasif kullanıcı giremez, açık oturumu düşer.
5. **Korumalar**: kendi yönetici yetkisini alma ve kendini pasifleştirme yok; dersi olanın öğretim üyesi rolü alınamaz; dersin son eğitmeni çıkarılamaz;
   yalnız aktif öğretim üyesi atanır.
6. **Optik canlı önizleme**: sunucudaki gerçek düzende 4 örnek satır (anahtar, normal, okunamayan haneli, boş numaralı) renkli; yönetici kendi .txt'sini
   tarayıcıda deneyebilir (yüklenmez). Sınav türü kodları da bu sayfada.
7. Değişiklikler yalnız sonraki hesaplamalara uygulanır (sayfalarda uyarı kutusu); dönem sayfasındaki "kurallar değişti, yeniden hesapla" akışı Aşama 8'deki gibi.

### Aşama 11 – Paketleme, yapay zeka yer tutucusu, README
1. **Tek komut**: `docker compose up --build` → http://localhost. Port 80 doluysa `.env`'de `WEB_PORT`.
2. **API dışarı açılmaz**, yalnız nginx üzerinden `/api`; böylece yerel geliştirme (5080/5173) ile Docker aynı anda çalışabilir (aynı veritabanını kullanırlar).
3. **Migration API açılışında** (ayrı konteyner yok); demo hesapları yalnız boş veritabanında ve `Tohumlama__DemoHesaplar=true` iken.
4. **Demo verisi Docker'a da kurulabilir**: `./demo-veri-hazirla.sh --docker` (önce yedek).
5. **Yapay Zeka Yorumu kartı** iki analiz raporunda, "Yakında" rozetiyle; yazdırmada gizli. `SinavYorumuUretAsync` arayüzde hazır; istek öğrenci kişisel verisi içermez.
6. **CI'da Docker duman testi**: imajlar derlenir, sistem açılır, sağlık + SPA + giriş denenir.

## Demo ortamı
Demo verisi `./demo-veri-hazirla.sh --docker` ile yeniden kuruldu (önceki veritabanı `~/Stuff/sds-yedekler/` altına yedeklendi).
İki adres de aynı veritabanını kullanır:

| Adres | Ne |
|---|---|
| **http://localhost** | Docker: db + api + web (nginx). Durdurmak: `docker compose down` (veriler kalır) |
| http://localhost:5173 | Yerel geliştirme sunucuları (`./demo-baslat.sh`). Durdurmak: `./demo-durdur.sh --db-acik` |

| Hesap | Şifre |
|---|---|
| `hoca@selcuk.edu.tr` (Öğretim Üyesi) | `hoca10003*` |
| `admin@selcuk.edu.tr` (Yönetici) | `admin10001*` |
| `yonetici.hoca@selcuk.edu.tr` (Yönetici + Öğretim Üyesi) | `yonetici.hoca10002*` |

Örnek dosyalar: `tools/ornek-veri/cikti/`.

## Birleşik elle test listesi
Aşağıdaki adımlar http://localhost'ta (ya da 5173'te) sırayla yapılabilir. Beklenen değerler demo verisine göredir.
Veriyi bozan adımlardan sonra baştan başlamak için `./demo-veri-hazirla.sh --docker` yeterli; betik önce yedek alır.

### A. Kurulum ve giriş
1. **Tek komut**: temiz bir kopyada `cp .env.example .env`, `POSTGRES_PASSWORD` ve `Jwt__Anahtar`'ı doldurup `docker compose up --build`. http://localhost açılmalı.
   `Jwt__Anahtar` boşsa compose "Jwt__Anahtar tanimli olmali" mesajıyla durmalı.
2. **Giriş ve roller**:
   - `hoca` ders panosuna düşmeli.
   - `admin` yalnız yönetim paneline düşmeli.
   - `yonetici.hoca` ders panosuna düşmeli; üstte "Admin Yönetimi" düğmesi olmalı.
   - Yanlış şifre birkaç kez denenince geçici kilit mesajı çıkmalı.
3. **Şifremi unuttum**:
   - Giriş ekranında `hoca@selcuk.edu.tr` için talep oluşturun.
   - `admin` › Şifre Sıfırlama › Bekleyenler'de görünmeli. Altta şifre kuralını anlatan bilgi kutusu olmalı.
   - Onaylayınca hoca `hoca10003*` ile girmeli ve yeni şifre belirlemeye zorlanmalı.

### B. Ders panosu ve hazır analizler (hoca)
4. **Pano**: 2026-2027 Güz'de BIL301 (Vize ve Final tamamlanmış) ve boş MAT102 olmalı.
5. **Vize analizi** (BIL301 › Vize › Analiz Raporu):
   - Kartlar: giren 108/110, ortalama ≈ 59,9, başarılı 56. ÖÇ1 ≈ %52, ÖÇ2 ≈ %59.
   - Bölümler: puan ve harf dağılımı, öğrenme çıktıları, soru halkaları, şık dağılımı (kitapçık süzgeci), öğrenci incelemesi.
   - En altta "Yapay Zeka Yorumu" kartı, "Yakında" rozetiyle.
   - Yazdır önizlemesinde düğmeler ve yapay zeka kartı gizlenmeli.
6. **Final analizi** (açık uçlu): giren 108/110, ortalama ≈ 54,5, soru bazlı başarı halkaları; şık dağılımı olmamalı; yapay zeka kartı olmalı.
7. **Excel İndir** (iki analizde de): sade analiz Excel'i, harf sütunu ve harf dağılımıyla.
8. **Resmi Form (TF-BM-SBA-01)**, iki analizde de. Excel'de açıp **gözle** kontrol edin (bu ortamda Excel yoktu):
   - Üç sayfa olmalı: Analiz, Liste, İOK Kağıt.
   - Başlık bloğunda doküman no, ders ve sınav bilgileri olmalı. Puan aralığı tablosu 88–100 … 0–15 olmalı; ortalama, 0–15 hariç ortalama ve std. sapma doğru görünmeli.
   - Soru–çıktı matrisi 20 soruluk bloklarda olmalı; altında sınıf ortalaması ve zorluk derecesi bulunmalı.
   - **İki yerel grafik** olmalı: "Sorulara Göre Ortalama Puanlar" ve "Tüm Notlar için Histogram".
   - İOK Kağıt başlıklarında `#DEĞER!` olmamalı; "İyi Kağıt (… puan)" gibi metin görünmeli.
   - A4'e sığmalı; Sınav Tarihi hücresi boş olmalı.

### C. Canlı sınav girişi (hoca, MAT102)
9. **Çoktan seçmeli Vize sihirbazı**:
   1. Dosyalar: `optik.txt` ve `sinif-listesi.xlsx`. Özet "N öğrenci + 2 cevap anahtarı satırı" demeli. `optik-hatali-satir.txt` ile hatalı satır listesi görünmeli.
   2. Cevap anahtarı: 25 soru, 100 puan, 2 kitapçık. A ve B anahtar satırlarından ön seçili gelmeli ("Optikten Seç" ile değiştirilebilir).
   3. Eşleştirme: öneriler (benzer numara, okunamayan hane `?` vurgulu, ad benzerliği) görünmeli. Hepsini onaylayınca girmedi 2 kalmalı.
   4. Not düzenleme:
      - `proje-notlari.xlsx` ile yeni kalem "Proje" (ağırlıklı not %30) ekleyin.
      - Bir öğrenciye elle düzeltme yapın; "elle" rozeti çıkmalı.
      - Harf Notu sütunu olmalı. Özet istatistik ve Excel çalışmalı.
   5. Öğrenme çıktıları:
      - B kitapçığını `cevap-anahtari.txt`'teki eşlemeyle eşleştirin.
      - İki çıktı yazıp soruları matriste sürükleyerek işaretleyin.
      - Tamamla → analiz açılmalı.
10. **Açık uçlu Final** (MAT102 › Final):
    - Sınıf listesi yükleyin. Soru yapısı: 10 soru × 10 puan.
    - Not yükleme: şablonu indirin, `acik-uclu-puanlar.xlsx`'i yükleyin; satır uyarıları görünmeli. Tabloda bir öğrencinin soru puanını elle değiştirin.
    - Not düzenleme ve öğrenme çıktıları adımlarını tamamlayın; açık uçlu analiz açılmalı.
11. **Düzenlemeye Aç**:
    - Tamamlanmış bir sınavda "Düzenlemeye Aç" deyin: analiz kapanmalı, veriler korunmalı.
    - Yeniden tamamlayınca analiz geri gelmeli.

### D. Dönem değerlendirme (hoca, BIL301)
12. **Açılış**: Dönem Değerlendirmesini Aç ekranında şunlar görünmeli:
    - 110 öğrenci, 108 giren, "2 sınavlara girmedi".
    - Başarı %47,2 (Başarılı 51 · Şartlı 18 · Başarısız 39), ağırlıklı ortalama 56,65.
13. **Hesap kontrolü**: bir öğrenciyi elle hesaplayın: vize × 0,4 + etkin × 0,6, sonra yuvarlayın.
14. **Süzgeçler**:
    - Harf Notu Dağılımı'nda DC çubuğuna tıklayın: 18 öğrenci listelenmeli.
    - "Sınavlara girmedi (2)" seçilince yalnız o iki öğrenci görünmeli; "Kaldı" süzgecinde görünmemeli.
    - "Eksik liste" süzgecini deneyin.
15. **GANO**:
    - Bir DC'linin hücresine `2,60` yazın: "Geçti (GANO)" olmalı. `2,40` → "Kaldı (GANO)", boş → "Şartlı", `4,5` → hata mesajı.
    - "GANO Yükle" → `gano.xlsx`: Şartlı sayısı 0'a düşmeli.
16. **Bütünleme**:
    - BIL301'e bütünleme girin (açık uçlu, az öğrenci yeter). Finalden yüksek alanın etkin sınavı "(Büt)" olmalı.
    - Taslak bırakılırsa "… tamamlanmadığı için katılmadı" uyarısı çıkmalı.
17. **Dönem Excel'i**: "Excel İndir" ile 4 sayfa gelmeli; harfler, durum ve GANO sayfadakiyle aynı olmalı. Excel'de gözle bakın.
18. **Mobil ve yazdır**: dar ekranda yatay taşma olmamalı; yazdırırken süzgeçler gizlenmeli.

### E. Yönetim paneli (admin)
19. **Kullanıcı İşlemleri**:
    - "Öğretim Üyesi Ekle" ile yeni kullanıcı ekleyin: ilk şifre (`<e-posta@öncesi><personelNo>*`) bir kez gösterilmeli. Yeni hesapla girişte şifre değiştirme zorunlu olmalı.
    - "Yönetici Yap": kullanıcının açık oturumu kapanmalı, yeniden girişte yönetim paneli görünmeli.
    - Kendi satırınızda "Yetkiyi Al" ve "Pasifleştir" pasif olmalı.
    - Pasifleştirilen kullanıcı giremez, aktifleştirince girer.
20. **Ders eğitmenleri** (aynı sayfanın altı):
    - Yıl seçin, BIL301'e yeni kullanıcıyı eğitmen atayın: o kullanıcı dersi panosunda görmeli.
    - Çıkarınca görmemeli. Tek eğitmenin "×" düğmesi pasif olmalı.
    - Dersi olan kullanıcıdan öğretim üyesi rolü alınamamalı (API mesajı).
21. **Notlandırma Yönetmeliği**:
    - Not ölçeği çubuğu ve harf aralıkları (AA 90–100 … FF 0–49) görünmeli.
    - Vize'yi 30 yapınca Final ve Bütünleme 70 olmalı; toplam %100 dışında Kaydet pasif kalmalı.
    - Geçme eşiğini 70, çıktı eşiğini 40 yapıp kaydedin.
    - BIL301 dönem sayfasına dönün: sonuçlar **değişmemeli**, "kurallar değişti" uyarısı çıkmalı. "Güncel kurallarla yeniden hesapla" sonrası ağırlık kartı "Vize %30 · Final %70" olmalı.
    - Tamamlanmış sınavların analizindeki başarı oranı **değişmemeli** (snapshot).
    - Yeni bir sınav tamamlarsanız onun analizi 70 eşiğini kullanmalı.
    - Ayarları 40/60, 60, 50'ye geri alın.
22. **Harf şeması**:
    - "+ Yeni şema…" ile 4 harfli bir şema (A 85, B 70, C 55, F 0) deneyin.
    - Şartlı harf DC şemada yoksa hata listesi çıkmalı; C'yi şartlı seçince kaydedilmeli.
    - Varsayılan'a dönüp Dörtlü'yü silin. Kullanılan şemanın Sil düğmesi olmamalı.
    - Varsayılan'ın bir alt sınırını değiştirince "sürüm 2 olur" notu çıkmalı.
23. **Optik Form Ayarları**:
    - Canlı önizlemede 4 örnek satır renkli görünmeli (no mavi, tür mor, kitapçık sarı, ad yeşil, cevaplar kırmızı). Okunamayan haneli "2333010·7" olmalı; boş numara "boş" yazmalı.
    - Kitapçık başlangıç/bitişini 8 yapın: "çakışıyor" hatası çıkmalı ve Kaydet pasif olmalı. "Değişiklikleri Geri Al" ile düzeltin.
    - "Kendi .txt dosyanla dene" ile `tools/ornek-veri/cikti/optik.txt` ve `gercek-veri/ornek_optik_cikti.txt` deneyin: alanlar doğru renklenmeli.
    - Sınav türü kodunu Final için "1" yapınca "birden fazla" hatası çıkmalı.
    - Kaydedip yeni bir sınava optik yükleyin: yeni konumlar kullanılmalı. Sonra varsayılana geri alın (0–8, 18, 20, 21–41, 42–boş).

### F. Güvenlik ve dayanıklılık
24. `hoca` ile `/yonetim/kullanicilar` adresine gidin: sayfa açılmamalı (yönetim API'si 403 döner).
25. Başka eğitmenin dersinin adresini elle yazın: 403 / "erişim yok" görünmeli.
26. `docker compose down` → `docker compose up -d`: veriler korunmalı. Herhangi bir sayfada F5: sayfa (SPA yönlendirmesi) açılmalı.

## Bilinen eksikler
- TF-BM-SBA-01 gerçek şablonu yok; gelince hücre yerleşimi ona uydurulacak (`SinavFormuRaporu`).
- Excel çıktıları bu ortamda yalnız OpenXML doğrulayıcısıyla denetlendi; grafik ve sayfa yerleşimi Excel'de gözle bakılmalı (test 8 ve 17).
- Sınav tarihi alanı yok (formda boş). Kullanıcı bilgisi düzenleme ve yöneticinin ders oluşturması yok.
- HTTPS yok (yerel demo); gerçek sunucuda nginx'e sertifika gerekir.
- Yapay zeka servisi okul API'si gelince `IYapayZekaServisi`'nin gerçek uygulamasıyla bağlanacak (yorum üretme ve benzer çıktı önerisi).
- Sınav türü kodları (`1/2/3`) hâlâ `[AÇIK]`; gerçek dosyada yalnız `1` görüldü. Yönetim panelinden değiştirilebilir.

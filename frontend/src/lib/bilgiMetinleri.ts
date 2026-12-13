/**
 * Sayfaların üstündeki "Bilgi" kutusunda görünen metinler. Metinleri düzeltmek için yalnızca bu dosyayı değiştirmeniz yeterlidir.
 *
 * Yazım kuralları (yazimKurallari.ts, bilgiMetinleri.test.ts denetler): 2-4 kısa cümle, "siz" hitabı, düz ve resmi dil.
 * Emoji, ünlem, noktalı virgül, madde işareti, kalın yazı, uzun tire ve pazarlama sözcükleri kullanılmaz.
 * Tanıtım turlarının metinleri aynı kurallarla features/tur/turMetinleri.ts dosyasındadır.
 */
export const BILGI_METINLERI = {
  // Giriş ve hesap
  giris:
    'Kurumsal e-posta adresiniz ve şifrenizle giriş yapın. Rolünüze göre ders panosuna, bölüm yönetimine ya da Dekanlık ekranlarına yönlendirilirsiniz. Şifrenizi hatırlamıyorsanız "Şifremi unuttum" bağlantısıyla talep oluşturun, öğretim elemanlarının talebini bölüm başkanı, bölüm başkanlarınınkini Dekanlık onaylar.',
  sifreDegistir:
    'İlk girişinizde ya da şifreniz sıfırlandıktan sonra sisteme devam etmeden önce yeni bir şifre belirlemeniz gerekir. Mevcut şifrenizi ve iki kez yeni şifrenizi girin. Yeni şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.',

  // Dersler
  dersPanosu:
    'Seçili akademik yılda eğitmeni ya da yardımcısı olduğunuz dersler burada listelenir. Sınav girişi ve raporlar için dersin kartını açın. Dersler bölüm başkanı tarafından tanımlanır, eksik bir ders için bölüm başkanınıza başvurun.',
  dersSayfasi:
    'Dersin Vize, Final, Bütünleme ve Dönem Değerlendirme kartları burada yer alır. Sınav girişi, düzenleme ve analiz işlemleri kartların menüsünden yapılır. Dönem değerlendirmesi, vize ile final ya da vize ile bütünleme tamamlanmadan açılmaz.',

  // Çoktan seçmeli sınav sihirbazı
  coktanSecmeliDosyaYukleme:
    'Optik okuyucudan alınan .txt dosyasını ve OBİS sisteminden indirdiğiniz sınıf listesini yükleyin, iki şubeli derslerde iki liste yükleyebilirsiniz. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir. Dosyada okunamayan satırlar satır numarasıyla listelenir, bu kayıtları eşleştirme adımında kontrol edin.',
  coktanSecmeliCevapAnahtari:
    'Her kitapçık için doğru cevapları girin. Anahtarı optik dosyasındaki bir satırdan seçebilir, şıkları tek tek işaretleyebilir, ABCDE şeklinde metin olarak yapıştırabilir ya da soru kitapçığını (PDF veya DOCX) yükleyip yapay zekaya okutabilirsiniz. Yapay zekanın okuduğu sorular siz onaylamadan anahtara aktarılmaz. Birden fazla doğru şık için köşeli parantez kullanın, örneğin AB[CD]E.',
  coktanSecmeliEslestirme:
    'Optik kayıtlar sınıf listesindeki öğrencilerle öğrenci numarasına göre eşleştirilir. Numarası tutmayan kayıtlar için önerileri kontrol edip onaylayın ya da iki listeden seçerek elle eşleştirin. Sınıf listesinde olup optik dosyasında bulunmayan öğrenciler sınava girmemiş sayılır.',
  coktanSecmeliNotDuzenleme:
    'Tabloda ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi notları ya da ek puanları kalem olarak ekleyebilir, değerleri tablodan veya Excel dosyasından girebilirsiniz. Elle yapılan her puan değişikliği açıklamasıyla kaydedilir.',
  coktanSecmeliOgrenmeCiktilari:
    'Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Birden fazla kitapçık varsa önce kitapçık soru eşleştirmesini (isteğe bağlı şık eşlemesiyle) kaydetmeniz gerekir. Soru metinleri yüklendiyse eşleştirmeleri yapay zekadan önerebilirsiniz, öneriler siz kaydedene kadar geçerli olmaz. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.',

  // Açık uçlu sınav sihirbazı
  acikUcluSinifListesi:
    'OBİS sisteminden aldığınız sınıf listesini yükleyin, iki şubeli derslerde iki liste yükleyebilirsiniz. Listede SINAVNOTU ya da S1, S2 gibi soru puanı sütunları doluysa puanlar sonraki adımlarda dosyadan alınır. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir.',
  acikUcluSoruSayisi:
    'Sınavdaki soru sayısını ve maksimum puanı girin. Soru puanları varsayılan olarak eşit dağıtılır, isterseniz her sorunun tam puanını ayrı ayrı belirleyebilirsiniz. Elle girilen soru puanlarının toplamı maksimum puana eşit olmalıdır.',
  acikUcluNotYukleme:
    'Öğrenci puanlarını bu adımda girin. Doldurduğunuz şablonu ya da ayrı bir puan dosyasını yükleyebilir, puanları tabloya tek tek de yazabilirsiniz. Öğrenme çıktısı analizi için soru bazlı puan gerekir. Yalnızca toplam puan girilirse çıktı başarısı hesaplanmaz.',
  acikUcluNotDuzenleme:
    'Tabloda önceki adımda girilen puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi notları ya da ek puanları kalem olarak ekleyebilir, değerleri tablodan veya Excel dosyasından girebilirsiniz. Elle yapılan her puan değişikliği açıklamasıyla kaydedilir.',
  acikUcluOgrenmeCiktilari:
    'Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Çıktı başarısı yalnızca soru bazlı puanı girilmiş öğrencilerden hesaplanır. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.',

  // Raporlar
  sinavAnalizi:
    'Tamamlanan sınavın puan dağılımı, soru ve şık bazlı başarısı ve öğrenme çıktısı sonuçları burada gösterilir. Öğrenci cevapları Öğrenci Performans İncelemesi bölümünde, seçilen sayıda iyi, orta ve kötü kağıt da İyi / Orta / Kötü Kağıtlar bölümünde görünür. Sınavın Değerlendirmesi bölümüne yazdığınız ya da yapay zekaya taslağını hazırlattığınız metin resmi forma (TF-BM-SBA-01) aktarılır ve form analiz Excel dosyasıyla birlikte sağ üstteki düğmelerden indirilir.',
  acikUcluAnaliz:
    'Açık uçlu sınavın puan ve harf notu dağılımı, soru bazlı başarısı ve öğrenme çıktısı sonuçları burada gösterilir. Soru bazlı değerler yalnızca soru puanı girilmiş öğrencilerden hesaplanır. Sınavın Değerlendirmesi bölümüne yazılan metin resmi forma (TF-BM-SBA-01) aktarılır ve form analiz Excel dosyasıyla birlikte sağ üstteki düğmelerle indirilir.',
  donemDegerlendirme:
    'Ağırlıklı ortalama, harf notu ve Geçti, Şartlı, Kaldı durumları tamamlanmış sınavlardan hesaplanır. Şartlı harf (DC) alan öğrenciler Şartlı olarak gösterilir. Yönetmelik sonradan değişirse sonuçlar değişmez, güncel kurallar için yeniden hesaplama yapın.',

  // Dekanlık
  dekanlikBolumler:
    'Fakültenin bölümleri ve bölüm başkanları bu sayfada tanımlanır. Bölüm başkanı atandığında önceki başkanın başkanlık yetkisi kalkar. Bölüm başkanlarının şifresini buradan sıfırlayabilirsiniz, geçici şifre yalnız bir kez gösterilir.',
  dekanlikDonemler:
    'Akademik dönemleri bu sayfadan açar, kapatır ve arşivlersiniz. Bölüm başkanları yalnız açık dönemlere ders ekleyebilir, kapalı dönemde sınav işlemleri sürer. Arşivlenen dönem salt okunur olur ve bu işlem geri alınamaz.',

  // Bölüm başkanı
  bolumDersler:
    'Bölümünüzün seçili yıldaki dersleri burada listelenir. Açık dönemlere ders ekleyebilir, dersin adını ve bilgilerini düzenleyebilir, derslere öğretim elemanı atayabilirsiniz. Sınav kaydı olan ders silinemez.',
  bolumAktarim:
    'Bölümünüzün derslerini, öğrenme çıktılarını, öğretim elemanlarını ve ders atamalarını Bologna sitesinden ya da Excel şablonuyla toplu aktarabilirsiniz. Bologna\'da e-posta olmadığından hocalar bölümdeki kullanıcılarla adından eşleştirilir, eşleşmeyenlerin e-postası Excel ile tamamlanır. Okunan veri önce sistemdeki verilerle karşılaştırılır, siz onaylayana kadar hiçbir şey değişmez ve hiçbir kayıt silinmez. Yeni açılan hesapların geçici şifreleri tek seferlik bir Excel listesinde verilir.',
  bolumKullanicilar:
    'Bölümünüzdeki öğretim elemanı ve yardımcı öğretim elemanı hesapları bu sayfada yönetilir. Yeni hesabın ilk şifresi rastgele üretilir, yalnız bir kez gösterilir ve ilk girişte değiştirilmesi gerekir. Kullanıcılar silinmez, pasifleştirilir, böylece dersleri ve kayıtları korunur.',
  bolumSifreTalepleri:
    'Bölümünüzdeki öğretim elemanlarının ve yardımcıların şifre sıfırlama talepleri burada listelenir. Onayladığınız talepte rastgele bir geçici şifre üretilir ve yalnız bir kez gösterilir. Talebi gönderenin kimliğinden emin değilseniz onaylamadan önce kullanıcıyla iletişime geçin.',

  // Rapor gönderme
  bolumRaporlar:
    'Öğretim elemanlarının bölümünüze gönderdiği sınav analizleri ve dönem değerlendirmeleri burada listelenir. Görüntüle ile raporu salt okunur açabilir, yazdırabilir ve Excel olarak indirebilirsiniz. Düzeltilmesi gereken bir nokta varsa Revizyon İste ile açıklamanızı yazın. Rapor öğretim elemanına geri döner ve yeniden gönderilene kadar bu listede görünmez.',
  dekanlikRaporlar:
    'Bölüm başkanlıklarına gönderilmiş tüm sınav analizleri ve dönem değerlendirmeleri burada listelenir. Raporları salt okunur açabilir, yazdırabilir ve indirebilirsiniz. Revizyon isteğini bölüm başkanı yapar.',

  // İşlem kayıtları
  islemKayitlari:
    'Sistemde yapılan işlemler kim tarafından, hangi rolle ve ne zaman yapıldığıyla birlikte listelenir. Tarih aralığı, kullanıcı, işlem türü ve ders filtreleriyle arama yapabilir, listeyi Excel olarak indirebilirsiniz. Kayıtlar değiştirilemez ve silinmez.',

  // Dekanlık ayarları
  yonetimSifreTalepleri:
    'Kullanıcıların "Şifremi unuttum" bağlantısıyla oluşturduğu talepler bu sayfada listelenir. Onayladığınız talepte rastgele bir geçici şifre üretilir ve yalnız bir kez gösterilir, kullanıcı ilk girişte yeni şifre belirler. Talebi gönderenin kimliğinden emin değilseniz onaylamadan önce kullanıcıyla iletişime geçin.',
  yonetimNotlandirma:
    'Harf notu şemalarını, sınav ağırlıklarını, geçme eşiğini ve şartlı geçme kurallarını bu sayfadan düzenlersiniz. Vize ve final ağırlıklarının toplamı yüzde 100 olmalıdır. Değişiklikler tamamlanmış sınavları ve açılmış dönem değerlendirmelerini değiştirmez, bundan sonraki hesaplamalarda kullanılır.',
  yonetimOptikForm:
    'Optik okuyucu dosyasındaki alanların satırdaki yerleri buradan tanımlanır. Konumlar 0\'dan başlar ve bitiş konumu alana dahildir. Kaydetmeden önce önizlemede alanların doğru okunduğunu kontrol edin, değişiklik daha önce yüklenmiş sınavları etkilemez.',
} as const

export type BilgiAnahtari = keyof typeof BILGI_METINLERI

/** docs/ozet.md ve testler için: anahtarın hangi sayfaya ait olduğu. */
export const BILGI_SAYFA_ADLARI: Record<BilgiAnahtari, string> = {
  giris: 'Giriş',
  sifreDegistir: 'Şifre Değiştirme',
  dersPanosu: 'Ders Panosu (Derslerim)',
  dersSayfasi: 'Ders Sayfası',
  coktanSecmeliDosyaYukleme: 'Çoktan Seçmeli · 1. Dosya Yükleme',
  coktanSecmeliCevapAnahtari: 'Çoktan Seçmeli · 2. Cevap Anahtarı',
  coktanSecmeliEslestirme: 'Çoktan Seçmeli · 3. Veri Eşleştirme',
  coktanSecmeliNotDuzenleme: 'Çoktan Seçmeli · 4. Not Düzenleme',
  coktanSecmeliOgrenmeCiktilari: 'Çoktan Seçmeli · 5. Öğrenme Çıktıları',
  acikUcluSinifListesi: 'Açık Uçlu · 1. Sınıf Listesi',
  acikUcluSoruSayisi: 'Açık Uçlu · 2. Soru Sayısı',
  acikUcluNotYukleme: 'Açık Uçlu · 3. Not Yükleme',
  acikUcluNotDuzenleme: 'Açık Uçlu · 4. Not Düzenleme',
  acikUcluOgrenmeCiktilari: 'Açık Uçlu · 5. Öğrenme Çıktıları',
  sinavAnalizi: 'Sınav Başarı Analiz Raporu (çoktan seçmeli)',
  acikUcluAnaliz: 'Açık Uçlu Sınav Analizi',
  donemDegerlendirme: 'Dönem Değerlendirme',
  dekanlikBolumler: 'Dekanlık · Bölümler',
  dekanlikDonemler: 'Dekanlık · Akademik Dönemler',
  bolumDersler: 'Bölüm Yönetimi · Bölüm Dersleri',
  bolumAktarim: 'Bölüm Yönetimi · Bologna\'dan Ders Verisi Aktar',
  bolumKullanicilar: 'Bölüm Yönetimi · Bölüm Kullanıcıları',
  bolumSifreTalepleri: 'Bölüm Yönetimi · Şifre Sıfırlama Talepleri',
  islemKayitlari: 'İşlem Kayıtları (üç rolde ortak)',
  bolumRaporlar: 'Bölüm Yönetimi · Raporlar',
  dekanlikRaporlar: 'Dekanlık · Raporlar',
  yonetimSifreTalepleri: 'Dekanlık · Şifre Sıfırlama Talepleri',
  yonetimNotlandirma: 'Dekanlık · Notlandırma Yönetmeliği',
  yonetimOptikForm: 'Dekanlık · Optik Form Ayarları',
}

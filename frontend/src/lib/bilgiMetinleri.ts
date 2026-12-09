/**
 * Sayfaların üstündeki "Bilgi" kutusunda görünen metinler. Metinleri düzeltmek için yalnızca bu dosyayı değiştirmeniz yeterlidir.
 *
 * Yazım kuralları (bilgiMetinleri.test.ts denetler): 2-4 kısa cümle, "siz" hitabı, düz ve resmi dil.
 * Emoji, ünlem, madde işareti, kalın yazı, uzun tire ve pazarlama sözcükleri kullanılmaz.
 */
export const BILGI_METINLERI = {
  // Giriş ve hesap
  giris:
    'Bu sayfadan kurumsal e-posta adresiniz ve şifrenizle sisteme giriş yaparsınız. Öğretim üyeleri ders panosuna, yöneticiler yönetim paneline yönlendirilir. Şifrenizi hatırlamıyorsanız "Şifremi unuttum" bağlantısıyla talep oluşturun; şifreniz yönetici onayından sonra sıfırlanır.',
  sifreDegistir:
    'İlk girişinizde ya da şifreniz sıfırlandıktan sonra sisteme devam etmeden önce yeni bir şifre belirlemeniz gerekir. Mevcut şifrenizi ve iki kez yeni şifrenizi girin. Yeni şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.',

  // Dersler
  dersPanosu:
    'Bu sayfada seçili akademik yılda eğitmeni olduğunuz dersler listelenir. Sınav girmek ya da raporlara ulaşmak için ilgili dersin kartını açın; yeni bir ders tanımlamak için "Yeni Ders Ekle" düğmesini kullanın. Geçmiş yılların derslerini görmek için Akademik Yıl seçimini değiştirin.',
  dersSayfasi:
    'Bu sayfada dersin Vize, Final, Bütünleme ve Dönem Değerlendirme kartları yer alır. Yeni sınav girişi, girilmiş bir sınavı düzenleme ya da analiz için ilgili kartın menüsünü kullanın. Dönem değerlendirmesi, vize ile final ya da vize ile bütünleme sınavları tamamlanmadan açılmaz.',

  // Çoktan seçmeli sınav sihirbazı
  coktanSecmeliDosyaYukleme:
    'Optik okuyucudan alınan .txt dosyasını ve OBİS sisteminden indirdiğiniz sınıf listesini yükleyin; iki şubeli derslerde iki liste yükleyebilirsiniz. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir. Dosyada okunamayan satırlar satır numarasıyla listelenir; bu kayıtları eşleştirme adımında kontrol edin.',
  coktanSecmeliCevapAnahtari:
    'Her kitapçık için doğru cevapları girin. Anahtarı optik dosyasındaki bir satırdan seçebilir, şıkları tek tek işaretleyebilir ya da ABCDE şeklinde metin olarak yapıştırabilirsiniz. Birden fazla doğru şık için köşeli parantez kullanın, örneğin AB[CD]E.',
  coktanSecmeliEslestirme:
    'Bu adımda optik kayıtları, sınıf listesindeki öğrencilerle öğrenci numarasına göre eşleştirilir. Numarası tutmayan kayıtlar için sistemin önerdiği eşleştirmeleri kontrol edip onaylayın ya da iki listeden seçerek elle eşleştirin. Sınıf listesinde olup optik dosyasında bulunmayan öğrenciler sınava girmemiş sayılır.',
  coktanSecmeliNotDuzenleme:
    'Bu tabloda cevap anahtarına göre hesaplanan ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi ağırlıklı notları ya da ek puanları kalem olarak ekleyebilir, değerlerini tablodan veya Excel dosyasından girebilirsiniz. Elle yaptığınız her puan değişikliği açıklamasıyla birlikte kayıt altına alınır.',
  coktanSecmeliOgrenmeCiktilari:
    'Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Birden fazla kitapçık varsa önce kitapçık soru eşleştirmesini kaydetmeniz gerekir. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.',

  // Açık uçlu sınav sihirbazı
  acikUcluSinifListesi:
    'OBİS sisteminden aldığınız sınıf listesini yükleyin; iki şubeli derslerde iki liste yükleyebilirsiniz. Listede SINAVNOTU ya da S1, S2 gibi soru puanı sütunları doluysa puanlar sonraki adımlarda dosyadan alınır. Sınav tarihi isteğe bağlıdır, girilirse raporlarda gösterilir.',
  acikUcluSoruSayisi:
    'Sınavdaki soru sayısını ve maksimum puanı girin. Soru puanları varsayılan olarak eşit dağıtılır; isterseniz her sorunun tam puanını ayrı ayrı belirleyebilirsiniz. Elle girilen soru puanlarının toplamı maksimum puana eşit olmalıdır.',
  acikUcluNotYukleme:
    'Öğrenci puanlarını bu adımda girin. Doldurduğunuz şablonu ya da ayrı bir puan dosyasını yükleyebilir, puanları tabloya tek tek de yazabilirsiniz. Öğrenme çıktısı analizi için soru bazlı puan gerekir; yalnızca toplam puan girilirse çıktı başarısı hesaplanmaz.',
  acikUcluNotDuzenleme:
    'Bu tabloda önceki adımda girilen ham puanlar, ek not kalemleri, düzeltilmiş puanlar ve harf notları birlikte gösterilir. Proje, ödev gibi ağırlıklı notları ya da ek puanları kalem olarak ekleyebilir, değerlerini tablodan veya Excel dosyasından girebilirsiniz. Elle yaptığınız her puan değişikliği açıklamasıyla birlikte kayıt altına alınır.',
  acikUcluOgrenmeCiktilari:
    'Dersin öğrenme çıktılarını ekleyin ya da bu ders için daha önce tanımlanmış çıktıları getirin, ardından her çıktıyı ilgili sorularla eşleştirin. Çıktı başarısı yalnızca soru bazlı puanı girilmiş öğrencilerden hesaplanır. "Kaydet ve Analizi Gör" düğmesiyle sınav tamamlanır ve analiz raporu açılır.',

  // Raporlar
  sinavAnalizi:
    'Bu rapor, tamamlanan sınavın puan dağılımını, soru ve şık bazlı başarısını ve öğrenme çıktısı sonuçlarını gösterir. Öğrenci Performans İncelemesi bölümünden bir öğrencinin cevaplarını tek tek görebilirsiniz. Resmi form (TF-BM-SBA-01) ve sade analiz Excel dosyası sağ üstteki düğmelerle indirilir.',
  acikUcluAnaliz:
    'Bu rapor, açık uçlu sınavın puan ve harf notu dağılımını, soru bazlı başarısını ve öğrenme çıktısı sonuçlarını gösterir. Soru bazlı değerler yalnızca soru puanı girilmiş öğrencilerden hesaplanır. Resmi form (TF-BM-SBA-01) ve sade analiz Excel dosyası sağ üstteki düğmelerle indirilir.',
  donemDegerlendirme:
    'Bu sayfa, tamamlanmış sınavlardan ağırlıklı ortalamayı, harf notlarını ve Geçti, Şartlı, Kaldı durumlarını hesaplar. Şartlı durumdaki öğrencilerin sonucunun belirlenmesi için "GANO Yükle" düğmesiyle GANO dosyasını yükleyin. Yönetmelik sonradan değişirse rapor açıldığı andaki kurallarla kalır; güncel kuralları uygulamak için yeniden hesaplama yapmanız gerekir.',

  // Yönetim paneli
  yonetimSifreTalepleri:
    'Kullanıcıların "Şifremi unuttum" bağlantısıyla oluşturduğu talepler bu sayfada listelenir. Onayladığınız talepte kullanıcının şifresi sayfanın altındaki kurala göre sıfırlanır ve ilk girişte yeni şifre belirlemesi istenir. Talebi gönderenin kimliğinden emin değilseniz onaylamadan önce kullanıcıyla iletişime geçin.',
  yonetimKullanicilar:
    'Bu sayfada öğretim üyesi ekleyebilir, yönetici yetkisi verip alabilir ve derslere eğitmen atayabilirsiniz. Yeni kullanıcının ilk şifresi sayfadaki kurala göre oluşturulur ve ilk girişte değiştirilmesi zorunludur. Kullanıcılar silinmez, pasifleştirilir; böylece dersleri ve kayıtları korunur.',
  yonetimNotlandirma:
    'Harf notu şemalarını, sınav ağırlıklarını, geçme eşiğini ve şartlı geçme kurallarını bu sayfadan düzenlersiniz. Vize ve final ağırlıklarının toplamı yüzde 100 olmalıdır. Değişiklikler tamamlanmış sınavları ve açılmış dönem değerlendirmelerini değiştirmez, bundan sonraki hesaplamalarda kullanılır.',
  yonetimOptikForm:
    'Optik okuyucu dosyasındaki alanların satırdaki yerlerini bu sayfadan tanımlarsınız. Konumlar 0\'dan başlar ve bitiş konumu alana dahildir. Kaydetmeden önce önizlemede alanların doğru okunduğunu kontrol edin; değişiklik daha önce yüklenmiş sınavları etkilemez.',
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
  yonetimSifreTalepleri: 'Yönetim · Şifre Sıfırlama Talepleri',
  yonetimKullanicilar: 'Yönetim · Kullanıcı İşlemleri',
  yonetimNotlandirma: 'Yönetim · Notlandırma Yönetmeliği',
  yonetimOptikForm: 'Yönetim · Optik Form Ayarları',
}

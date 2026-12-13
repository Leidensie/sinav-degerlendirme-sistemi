/**
 * Rol tanıtım turlarının metinleri (GEREKSINIMLER-v2 §9). Metinleri düzeltmek için yalnızca bu dosyayı değiştirmeniz yeterlidir.
 *
 * Yazım kuralları bilgi kutularıyla aynıdır (lib/yazimKurallari.ts, tur.test.ts denetler): her açıklama 2-4 kısa cümle,
 * "siz" hitabı, düz ve resmi dil. Emoji, ünlem, noktalı virgül, madde işareti, kalın yazı, uzun tire ve pazarlama sözcükleri kullanılmaz.
 *
 * `hedef`: vurgulanacak öğenin `data-tur` değeri. Hedefsiz adım ekranın ortasında açılır. Hedef sayfada yoksa adım ortada açılır,
 * `yoksaAtla` verilmişse hiç gösterilmez (örneğin tek rolü olan kullanıcıda çalışma alanı geçişi).
 */

export type TurAdimi = { hedef?: string; yoksaAtla?: boolean; baslik: string; metin: string }

export type TurAnahtari = 'ogretimElemani' | 'yardimci' | 'bolumBaskani' | 'dekanlik'

const CALISMA_ALANLARI: TurAdimi = {
  hedef: 'calisma-alanlari',
  yoksaAtla: true,
  baslik: 'Çalışma Alanları',
  metin:
    'Birden fazla rolünüz olduğu için ders ekranlarınız, bölüm yönetimi ve Dekanlık ekranları arasında buradan geçersiniz. Her çalışma alanının kendi tanıtım turu vardır ve alanı ilk açtığınızda bir kez gösterilir.',
}

const BILGI_DUGMESI: TurAdimi = {
  hedef: 'bilgi-dugmesi',
  baslik: 'Bilgi Düğmesi',
  metin:
    'Her sayfanın başlığının yanında bu düğme bulunur. Düğmeye bastığınızda sayfanın ne işe yaradığını anlatan kısa bir açıklama açılır ya da kapanır.',
}

const kullaniciMenusu = (neler: string): TurAdimi => ({
  hedef: 'kullanici-menusu',
  baslik: 'Kullanıcı Menüsü',
  metin: `${neler} için bu menüyü kullanın. Bu turu yeniden görmek isterseniz menüdeki Turu Başlat seçeneğine basın.`,
})

export const TURLAR: Record<TurAnahtari, { ad: string; adimlar: TurAdimi[] }> = {
  ogretimElemani: {
    ad: 'Öğretim Elemanı',
    adimlar: [
      {
        baslik: 'Sınav Değerlendirme Sistemine Hoş Geldiniz',
        metin:
          'Bu kısa tur, öğretim elemanı olarak kullanacağınız ekranları tanıtır. Turu istediğiniz an kapatabilir, daha sonra kullanıcı menüsündeki Turu Başlat seçeneğiyle yeniden açabilirsiniz.',
      },
      CALISMA_ALANLARI,
      {
        hedef: 'akademik-yil',
        baslik: 'Akademik Yıl',
        metin:
          'Dersler güncel akademik yıla göre listelenir. Geçmiş yılların derslerini ve raporlarını görmek için buradan yıl seçin.',
      },
      {
        hedef: 'ders-listesi',
        baslik: 'Dersleriniz',
        metin:
          'Eğitmeni ya da yardımcısı olduğunuz dersler dönemlere göre kart olarak listelenir. Dersler bölüm başkanı tarafından tanımlanır, eksik bir ders için bölüm başkanınıza başvurun. Sınav girişi için dersin kartını açın.',
      },
      {
        baslik: 'Ders Sayfası',
        metin:
          'Ders sayfasında Vize, Final, Bütünleme ve Dönem Değerlendirme kartları yer alır. Sınav girişi kartın menüsünden başlar. Aynı sayfadaki Yardımcı Öğretim Elemanları kartından derse yardımcı öğretim elemanı atayabilir ya da yetkisini kaldırabilirsiniz.',
      },
      {
        baslik: 'Sınav Sihirbazı',
        metin:
          'Çoktan seçmeli sınavda sırasıyla dosya yükleme, cevap anahtarı, veri eşleştirme, not düzenleme ve öğrenme çıktıları adımlarını tamamlarsınız. Açık uçlu sınavda optik dosya yerine sınıf listesi ve puanlar kullanılır. Son adımda sınav tamamlanır ve analiz raporu açılır.',
      },
      {
        baslik: 'Raporların Gönderilmesi',
        metin:
          'Sınav analizi ve dönem değerlendirmesi ders sayfasındaki Raporlar kartındaki Bölüme Gönder düğmesiyle bölüm başkanına iletilir. Bölüm başkanı revizyon isterse rapor açıklamasıyla birlikte size döner. Gönderilmiş raporun sınavında değişiklik yaparsanız rapor taslağa döner.',
      },
      BILGI_DUGMESI,
      kullaniciMenusu('Şifrenizi değiştirmek, kendi ve yardımcılarınızın işlem kayıtlarını görmek ve oturumu kapatmak'),
    ],
  },

  yardimci: {
    ad: 'Yardımcı Öğretim Elemanı',
    adimlar: [
      {
        baslik: 'Sınav Değerlendirme Sistemine Hoş Geldiniz',
        metin:
          'Bu kısa tur, yardımcı öğretim elemanı olarak kullanacağınız ekranları tanıtır. Turu istediğiniz an kapatabilir, daha sonra kullanıcı menüsündeki Turu Başlat seçeneğiyle yeniden açabilirsiniz.',
      },
      {
        hedef: 'akademik-yil',
        baslik: 'Akademik Yıl',
        metin:
          'Dersler güncel akademik yıla göre listelenir. Geçmiş yıllarda yardımcısı olduğunuz dersleri görmek için buradan yıl seçin.',
      },
      {
        hedef: 'ders-listesi',
        baslik: 'Atandığınız Dersler',
        metin:
          'Öğretim elemanının sizi yardımcı olarak atadığı dersler Yardımcı etiketiyle listelenir. Yetkiniz atandığınız ders ve dönemle sınırlıdır.',
      },
      {
        baslik: 'Yapabilecekleriniz',
        metin:
          'Atandığınız derste sınav girişi, puanlama, eşleştirme, öğrenme çıktıları ve analiz işlemlerini öğretim elemanıyla aynı ekranlardan yaparsınız. Raporu bölüm başkanlığına göndermek ve yardımcı atamak dersin öğretim elemanına aittir.',
      },
      {
        baslik: 'İşlem Kayıtları',
        metin:
          'Yaptığınız her işlem kendi adınızla kaydedilir ve dersin öğretim elemanı bu kayıtları görebilir. Kendi kayıtlarınızı kullanıcı menüsündeki İşlem Kayıtlarım sayfasından izleyebilirsiniz.',
      },
      BILGI_DUGMESI,
      kullaniciMenusu('Şifrenizi değiştirmek, işlem kayıtlarınızı görmek ve oturumu kapatmak'),
    ],
  },

  bolumBaskani: {
    ad: 'Bölüm Başkanı',
    adimlar: [
      {
        baslik: 'Bölüm Yönetimine Hoş Geldiniz',
        metin:
          'Bu kısa tur, bölüm başkanı olarak kullanacağınız ekranları tanıtır. Bölüm Yönetimi ekranlarında yalnız kendi bölümünüzün verilerini görürsünüz.',
      },
      {
        baslik: 'Başlangıç Sırası',
        metin:
          'Yeni kurulumda dersleri, öğrenme çıktılarını, hesapları ve atamaları Bologna şablonuyla tek seferde aktarabilir ya da elle tek tek girebilirsiniz. Elle girişte önce Bölüm Kullanıcıları sayfasından hesapları açın, sonra Bölüm Dersleri sayfasında dersleri ekleyip eğitmenlerini atayın. Ders eklemek için ilgili akademik dönemin Dekanlık tarafından açılmış olması gerekir.',
      },
      CALISMA_ALANLARI,
      {
        hedef: 'yan-menu-dersler',
        baslik: 'Bölüm Dersleri',
        metin:
          'Açık dönemlere ders ekler, ders bilgilerini düzenler ve derslere öğretim elemanı atarsınız. Sınav kaydı olan ders silinemez.',
      },
      {
        hedef: 'bologna-aktar',
        yoksaAtla: true,
        baslik: 'Bologna Aktarımı',
        metin:
          'Bu düğmeyle ders verisini doğrudan Bologna sitesinden okur ya da doldurduğunuz Excel şablonunu yüklersiniz. Sistem önce yeni, değişen ve aynı kayıtları gösterir, siz onaylayınca uygular. Açılan hesapların geçici şifreleri tek seferlik bir Excel listesinde verilir.',
      },
      {
        hedef: 'yan-menu-kullanicilar',
        baslik: 'Bölüm Kullanıcıları',
        metin:
          'Öğretim elemanı ve yardımcı öğretim elemanı hesaplarını burada açarsınız. Yeni hesabın geçici şifresi yalnız bir kez gösterilir ve kullanıcı ilk girişte şifresini değiştirir.',
      },
      {
        hedef: 'yan-menu-sifre-talepleri',
        baslik: 'Şifre Sıfırlama',
        metin:
          'Bölümünüzdeki kullanıcıların şifre sıfırlama talepleri burada listelenir. Onayladığınız talepte yeni bir geçici şifre üretilir ve yalnız bir kez gösterilir.',
      },
      {
        hedef: 'yan-menu-raporlar',
        baslik: 'Raporlar',
        metin:
          'Öğretim elemanlarının gönderdiği sınav analizleri ve dönem değerlendirmeleri burada listelenir. Raporu salt okunur açabilir, düzeltilmesi gereken bir nokta varsa açıklama yazarak revizyon isteyebilirsiniz.',
      },
      {
        hedef: 'yan-menu-islem-kayitlari',
        baslik: 'İşlem Kayıtları',
        metin:
          'Bölümünüzde yapılan işlemleri kullanıcı, tarih, işlem türü ve ders filtreleriyle izleyebilirsiniz. Liste Excel dosyası olarak indirilebilir.',
      },
      kullaniciMenusu('Şifrenizi değiştirmek ve oturumu kapatmak'),
    ],
  },

  dekanlik: {
    ad: 'Dekanlık',
    adimlar: [
      {
        baslik: 'Dekanlık Ekranlarına Hoş Geldiniz',
        metin:
          'Bu kısa tur, Dekanlık olarak kullanacağınız ekranları tanıtır. Fakülte genelindeki dönemler, bölümler ve değerlendirme ayarları bu ekranlardan yönetilir.',
      },
      {
        baslik: 'Başlangıç Sırası',
        metin:
          'Yeni kurulumda önce Akademik Dönemler sayfasından güncel dönemi açın. Ardından bölümleri ve bölüm başkanlarını tanımlayın, notlandırma ve optik form ayarlarını kontrol edin. Bölüm başkanları dersleri yalnız açık dönemlere ekleyebilir.',
      },
      CALISMA_ALANLARI,
      {
        hedef: 'yan-menu-bolumler',
        baslik: 'Bölümler',
        metin:
          'Fakültenin bölümlerini tanımlar ve her bölüme bir bölüm başkanı atarsınız. Bölüm başkanlarının şifresini de bu sayfadan sıfırlayabilirsiniz.',
      },
      {
        hedef: 'yan-menu-donemler',
        baslik: 'Akademik Dönemler',
        metin: 'Akademik dönemleri açar, kapatır ve arşivlersiniz. Arşivlenen dönem salt okunur olur ve bu işlem geri alınamaz.',
      },
      {
        hedef: 'yan-menu-sifre-talepleri',
        baslik: 'Şifre Sıfırlama',
        metin:
          'Bölüm başkanlarının şifre sıfırlama talepleri burada listelenir. Onayladığınız talepte yeni bir geçici şifre üretilir ve yalnız bir kez gösterilir.',
      },
      {
        hedef: 'yan-menu-raporlar',
        baslik: 'Raporlar',
        metin:
          'Bölüm başkanlıklarına gönderilmiş tüm sınav analizlerini ve dönem değerlendirmelerini salt okunur görüntüleyebilir ve indirebilirsiniz. Revizyon isteğini bölüm başkanı yapar.',
      },
      {
        hedef: 'yan-menu-islem-kayitlari',
        baslik: 'İşlem Kayıtları',
        metin: 'Fakültede yapılan tüm işlemler kullanıcı, rol ve tarihle birlikte listelenir. Kayıtlar değiştirilemez ve silinmez.',
      },
      {
        hedef: 'yan-menu-notlandirma',
        baslik: 'Notlandırma Yönetmeliği',
        metin:
          'Harf notu şemaları, sınav ağırlıkları ve geçme kuralları bu sayfada düzenlenir. Değişiklikler tamamlanmış sınavları değiştirmez, sonraki hesaplamalarda kullanılır.',
      },
      {
        hedef: 'yan-menu-optik-form',
        baslik: 'Optik Form Ayarları',
        metin:
          'Optik okuyucu dosyasındaki alanların konumları bu sayfada tanımlanır. Yaptığınız değişikliği kaydetmeden önce örnek bir satır üzerinde önizlemede kontrol edebilirsiniz.',
      },
      kullaniciMenusu('Şifrenizi değiştirmek ve oturumu kapatmak'),
    ],
  },
}

/** Driver.js düğme ve ilerleme metinleri. */
export const TUR_DUGMELERI = {
  ileri: 'İleri',
  geri: 'Geri',
  bitir: 'Bitir',
  ilerleme: '{{current}} / {{total}}',
} as const

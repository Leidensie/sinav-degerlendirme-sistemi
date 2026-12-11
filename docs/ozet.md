# SDS – Gece çalışması özeti (v2, Aşama 12a, yarım kaldı)

Önceki turun özeti: `git show 58f3877:docs/ozet.md`. Gereksinimler: `docs/GEREKSINIMLER-v2.md` (çelişkide v2 geçerli).

## Durum

- `docs/GEREKSINIMLER-v2.md` main'e commit'lendi ve push edildi (`58f3877`).
- **Aşama 12a** (`asama-12a-roller` branch'i) **yarım.** Kullanıcının isteğiyle durduruldu. Yarım iş `wip:` commit'i olarak branch'e push edildi.
  **PR açılmadı, main'e merge edilmedi.**
- Aşama 12b, 14 ve 13 hazırlığına (IDersVeriKaynagi, Excel şablon iskeleti) **başlanmadı.**
- Demo veritabanı **yeniden tohumlanmadı ve silinmedi.** Docker'daki eski sürüm (v1.0) durduruldu, veriler volume'da duruyor.

## Biten: backend (derleniyor, testler geçiyor)

Birim testleri 656, entegrasyon testleri 74 (önceden 646/67), hepsi geçiyor.

- **Roller** (`[Flags] Rol`): Dekanlik=1, OgretimElemani=2, BolumBaskani=4, Yardimci=8. Sayısal değerler eskileriyle uyumlu (Admin → Dekanlık, Öğretim Üyesi → Öğretim Elemanı).
- **Fakülte ve bölüm**: `Fakulte`, `Bolum`, `Kullanici.BolumId`, `Ders.BolumId`. Migration `RollerVeBolumler` mevcut dersleri ve öğretim elemanlarını
  "Teknoloji Fakültesi / Bilgisayar Mühendisliği"ne taşıyor.
- **Yardımcı**: `ders_yardimcilari` tablosu. Eğitmen kendi dersine bölümdeki yardımcıları atar ve çıkarır.
- **Akademik dönem durumu**: Açık, Kapalı, Arşiv.
  - Dönemi Dekanlık açar.
  - Kapalı dönemde yeni ders eklenemez.
  - Arşiv dönem salt okunurdur: global filtre değişiklik isteklerine 409 döner. Arşivden geri dönülmez.
- **Şifreler**: kurala dayalı ilk şifre kaldırıldı. Yeni hesap ve sıfırlamada 14 karakterlik rastgele geçici şifre üretilir ve yalnız bir kez gösterilir.
  - Öğretim elemanı ve yardımcının talepleri bölüm başkanına gider.
  - Bölüm başkanı ve Dekanlık talepleri Dekanlığa gider.
- **Yetki** sunucuda denetleniyor: `DersErisimHandler` (eğitmen/yardımcı, `DersSorumlusu`), `BolumErisimHandler` (rota `bolumId` = token'daki bölüm).
  `YetkisizHatasi` 403 döner. `YetkiTestleri.cs` her rol için 403 durumlarını sınıyor: başka bölüm, başka ders, yardımcının yetkisi dışındaki işlemler.
- **API**:
  - `api/bolumler/{bolumId}/…`: kullanıcılar, dersler, eğitmen atama, şifre talepleri.
  - `api/yonetim/…`: fakülte, bölümler, başkan atama ve şifre sıfırlama, dönemler.
  - `api/dersler/{id}/yardimcilar`.
  - Ders ekleme, düzenleme ve silme artık yalnız bölüm başkanında (`POST /api/dersler` kaldırıldı).
- **Demo hesapları** (tohumlayıcıda):

  | Hesap | Şifre | Rol |
  |---|---|---|
  | dekanlik@selcuk.edu.tr | Dekanlik.2026! | Dekanlık |
  | bolum.baskani@selcuk.edu.tr | Baskan.2026! | Bölüm Başkanı + Öğretim Elemanı |
  | hoca@selcuk.edu.tr | Hoca.2026! | Öğretim Elemanı |
  | hoca2@selcuk.edu.tr | Hoca2.2026! | Öğretim Elemanı |
  | yardimci@selcuk.edu.tr | Yardimci.2026! | Yardımcı |

## Yarım: frontend (derlenmiyor olabilir, test edilmedi)

Yazılanlar:
- `auth/types.ts` ve `yonlendirme.ts`: yeni roller, birleşik menü (`calismaAlanlari`), rol etiketleri. Testler güncellendi.
- `RolGerekli` artık bir rol listesi alıyor. `AnaLayout` (çalışma alanı sekmeleri) ve `KullaniciMenusu` (roller, bölüm) güncellendi.
- `GeciciSifreKutusu` (geçici şifreyi bir kez gösterir).
- `admin/`:
  - `SifreTalepleriSayfasi` ortak hale geldi (`taban` prop'u).
  - `api.ts` Dekanlık kancalarını içeriyor.
  - Yeni sayfalar `BolumlerSayfasi` ve `DonemlerSayfasi`.
  - `YonetimLayout` ve paylaşılan `YanMenuluDuzen`.
  - `KullaniciIslemleriSayfasi` silindi.
- `bolum/`:
  - `api.ts`, `BolumLayout`, `BolumKullanicilariSayfasi`.
  - Ders formu: `semalar.ts` ve `bolum.test.ts`.
  - `dersler/`'den taşınan `YeniDersModali`, `DersDuzenleModali`, `DersSilModali`.
- `dersler/api.ts`: ders ekleme, düzenleme ve silme kancaları kaldırıldı, yardımcı kancaları eklendi. `types.ts` yeni alanları içeriyor.
- Backend'e küçük ek: `GET api/yonetim/bolumler/{id}/kullanicilar` (başkan atarken seçim için).

## Sıradaki adımlar

1. `features/bolum/BolumDersleriSayfasi.tsx` yazılacak (yarıda kaldığım yer):
   - yıl seçimi ve ders tablosu;
   - "Yeni Ders Ekle" (`YeniDersModali`, `acikDonemler` ile);
   - düzenle/sil (modallar artık `ders: BolumDersi | null` alıyor);
   - eğitmen ata/çıkar (`useBolumDersIslemi`).
2. `app/router.tsx`:
   - `/dersler` → `RolGerekli roller={['OgretimElemani','Yardimci']}`;
   - `/bolum` → `BolumLayout` (dersler, kullanicilar, sifre-talepleri: `taban={'/bolumler/'+bolumId}`);
   - `/yonetim` → bolumler, donemler, sifre-talepleri (`taban="/yonetim"`), notlandirma, optik-form;
   - `KullaniciIslemleriSayfasi` importu kaldırılacak.
3. `DersPanosuSayfasi`:
   - "Yeni Ders Ekle" düğmesi ve `YeniDersModali` kaldırılacak;
   - kartta "Yardımcı" rozeti ve dönem durumu gösterilecek.
4. `DersSayfasi`:
   - "Dersi Düzenle" ve "Dersi Sil" kaldırılacak;
   - eğitmen için Yardımcılar kartı (`useYardimciAdaylari`, `useYardimciIslemi`) eklenecek;
   - arşiv dönemde salt okunur bandı gösterilecek.
5. `lib/bilgiMetinleri.ts`:
   - yeni anahtarlar `dekanlikBolumler`, `dekanlikDonemler`, `bolumKullanicilar`, `bolumDersler`, `bolumSifreTalepleri` eklenecek, `BILGI_SAYFA_ADLARI` ile birlikte ve yazım kurallarına uyarak;
   - `yonetimKullanicilar` kaldırılacak;
   - `giris`, `dersPanosu` ve `yonetimSifreTalepleri` metinleri yeni rollere göre düzeltilecek.
6. `dersler.test.ts` ve `admin.test.ts` kırıklarına bakılacak. `npm run build`, `npm run lint` ve `npm test` geçirilecek.
7. `demo-veri-hazirla.sh` yeni akışa uyarlanacak:
   - Dekanlık dönemi açar;
   - başkan dersleri ekler;
   - hoca yardımcı atar.
8. Commit'ler ayrılacak, README ve ILERLEME güncellenecek (demo şifreleri). Ardından PR açılacak, CI beklenecek, merge edilecek.
9. Ardından sırasıyla Aşama 12b, Aşama 14 (Gemini, sahte servisle) ve Aşama 13 hazırlığı yapılacak.
10. Demo veritabanı yeniden tohumlanmadan önce `~/Stuff/sds-yedekler/` altına yedek alınacak.

## Kararlarım

- Roller sayısal değerle eşlendi: eski Admin Dekanlık, eski Öğretim Üyesi Öğretim Elemanı oldu.
- Migration'da tek varsayılan fakülte ve bölüm oluşturuluyor: "Teknoloji Fakültesi / Bilgisayar Mühendisliği". Fakülte adından emin değilim; Dekanlık değiştirebilir.
- Bölüm başkanlığı ayrı bir alanla değil, BolumBaskani rolü ve `Kullanici.BolumId` ile tutuluyor. Her bölümün bir başkanı olabilir, bunu servis denetliyor.
  Yeni başkan atanınca eskisinin başkanlık rolü kalkar. Başka rolü kalmazsa Öğretim Elemanı olur.
- Ders açma, düzenleme ve silme bölüm başkanına geçti.
- Dönemi Dekanlık açar; ders eklenirken dönem kendiliğinden oluşmaz.
- Kapalı dönemde sınav işleri sürer, yalnız yeni ders eklenmez.
- Arşiv yalnız Kapalı dönemden yapılır ve geri alınamaz.
- Yardımcı bir roldür. Bir derse ancak o bölümdeki aktif yardımcılar atanabilir.
  Yardımcı başka yardımcı atayamaz, dersi düzenleyemez, rapor gönderemez.
- Geçici şifre 14 karakterdir; karıştırılabilecek karakterler (0/O, 1/l/I) kullanılmaz.
  Kullanıcının seçtiği şifrenin kuralı değişmedi: en az 8 karakter, harf ve rakam.
- Dekanlık yalnız bölüm başkanlarının şifresini sıfırlar.
- Toplu hesap açma (Excel ve geçici şifre listesi) Aşama 13'teki veri aktarımına bırakıldı.

## Rol bazlı elle test listesi

Frontend bitince doldurulacak.

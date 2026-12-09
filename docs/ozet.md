# Aşama 8–11 özeti (çalışılıyor)

(Önceki özet git geçmişinde: `git show b253fe5:docs/ozet.md`.) Bu dosya her aşama bitince güncellenir; en sonda tüm aşamaların özeti ve tek bir elle test listesi olacak.

## Durum
| Aşama | Durum |
|---|---|
| 7. Açık uçlu | ✅ PR #9 ile merge edildi |
| 8. Dönem değerlendirme | ✅ PR #10 ile merge edildi |
| 9. Excel raporları | ✅ PR #11 ile merge edildi |
| 10. Yönetim paneli | ✅ PR #12 ile merge edildi |
| 11. Paketleme | PR açılıyor |

## Kararlarım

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
1. **Geçme eşiği birleştirmesi**: tek kaynak notlandırma yönetmeliği; analiz kuralları geçme eşiğini oradan okur, çıktı eşiği ayrı değer olarak aynı sayfada. Migration gerekmedi, eski snapshot'lar aynen kalır.
2. **Çoklu harf şeması**: ayrı bir ayar listesinde; etkin olan yönetmelikte. Alt sınırı değişen şema sürüm +1 (raporlarda "Varsayılan s.2" gibi izlenebilir). Kullanılan şema silinemez.
3. **Yeni kullanıcı** öğretim üyesi olarak eklenir (+ isteğe bağlı yönetici); ilk şifre = şifre sıfırlama kuralı, ilk girişte zorunlu değişiklik. Şifre yalnız ekleme yanıtında bir kez gösterilir.
4. **Silme yok, pasifleştirme var** (sınav kayıtları eğitmenine bağlı kalsın diye). Pasif kullanıcı giremez, açık oturumu düşer.
5. **Korumalar**: kendi yönetici yetkisini alma/kendini pasifleştirme yok; dersi olanın öğretim üyesi rolü alınamaz; dersin son eğitmeni çıkarılamaz; yalnız aktif öğretim üyesi atanır.
6. **Optik canlı önizleme**: sunucudaki gerçek düzende 4 örnek satır (anahtar, normal, okunamayan haneli, boş numaralı) renkli; yönetici kendi .txt'sini tarayıcıda deneyebilir (yüklenmez). Sınav türü kodları da bu sayfada.
7. Değişiklikler yalnız sonraki hesaplamalara uygulanır (sayfalarda uyarı kutusu); dönem sayfasındaki "kurallar değişti, yeniden hesapla" akışı Aşama 8'deki gibi.

### Aşama 11 – Paketleme, yapay zeka yer tutucusu, README
1. **Tek komut**: `docker compose up --build` → http://localhost. Port 80 doluysa `.env`'de `WEB_PORT`.
2. **API dışarı açılmaz**, yalnız nginx üzerinden `/api`; böylece yerel geliştirme (5080/5173) ile Docker aynı anda çalışabilir (aynı veritabanını kullanırlar).
3. **Migration API açılışında** (ayrı konteyner yok); demo hesapları yalnız boş veritabanında ve `Tohumlama__DemoHesaplar=true` iken.
4. **Demo verisi Docker'a da kurulabilir**: `./demo-veri-hazirla.sh --docker` (önce yedek).
5. **Yapay Zeka Yorumu kartı** iki analiz raporunda, "Yakında" rozetiyle; yazdırmada gizli. Arayüz `SinavYorumuUretAsync` hazır; istek öğrenci kişisel verisi içermez.
6. **CI'da Docker duman testi**: imajlar derlenir, sistem açılır, sağlık + SPA + giriş denenir.

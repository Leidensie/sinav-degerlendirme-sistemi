# Aşama 8–11 özeti (çalışılıyor)

(Önceki özet git geçmişinde: `git show b253fe5:docs/ozet.md`.) Bu dosya her aşama bitince güncellenir; en sonda tüm aşamaların özeti ve tek bir elle test listesi olacak.

## Durum
| Aşama | Durum |
|---|---|
| 7. Açık uçlu | ✅ PR #9 ile merge edildi |
| 8. Dönem değerlendirme | ✅ PR #10 ile merge edildi |
| 9. Excel raporları | ✅ PR #11 ile merge edildi |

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

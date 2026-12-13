import type { AktarimOnizlemesi, AtamaRolu, DegisiklikDurumu, DurumSayilari, KaynakOkumaDurumu } from './aktarimApi'

export const DURUM_ETIKETLERI: Record<DegisiklikDurumu, string> = {
  Yeni: 'Yeni',
  Degisen: 'Değişen',
  Ayni: 'Aynı',
  KaynaktaYok: 'Kaynakta yok',
  Atlandi: 'Atlanacak',
}

export const DURUM_ROZETLERI: Record<DegisiklikDurumu, string> = {
  Yeni: 'bg-emerald-100 text-emerald-800',
  Degisen: 'bg-amber-100 text-amber-800',
  Ayni: 'bg-gray-100 text-gray-600',
  KaynaktaYok: 'bg-sky-100 text-sky-800',
  Atlandi: 'bg-red-100 text-red-700',
}

export const rolAdi = (r: AtamaRolu) => (r === 'OgretimElemani' ? 'Öğretim Elemanı' : 'Yardımcı')

export const rollerMetni = (oe: boolean, y: boolean) => [oe ? 'Öğretim Elemanı' : null, y ? 'Yardımcı' : null].filter(Boolean).join(', ')

/** Uygulanacak (yeni ya da değişen) kayıt sayısı. */
export const uygulanacak = (s: DurumSayilari) => s.yeni + s.degisen

/** Onay penceresindeki özet: "3 yeni ders, 1 değişen ders, 4 hesap açılacak..." */
export function onayOzeti(o: AktarimOnizlemesi): string[] {
  const { dersler, ciktilar, personel, atamalar } = o.sayilar
  return [
    dersler.yeni > 0 ? `${dersler.yeni} ders açılacak` : null,
    dersler.degisen > 0 ? `${dersler.degisen} dersin bilgileri güncellenecek` : null,
    ciktilar.yeni > 0 ? `${ciktilar.yeni} öğrenme çıktısı eklenecek` : null,
    ciktilar.degisen > 0 ? `${ciktilar.degisen} öğrenme çıktısı güncellenecek` : null,
    personel.yeni > 0 ? `${personel.yeni} kişiye hesap açılacak` : null,
    personel.degisen > 0 ? `${personel.degisen} kişinin bilgileri ya da rolleri güncellenecek` : null,
    atamalar.yeni > 0 ? `${atamalar.yeni} ders ataması yapılacak` : null,
  ].filter((x): x is string => x !== null)
}

/** Yanıttaki base64 Excel'i indirir (sunucuda saklanmaz; yalnız bu sayfada indirilebilir). */
export function base64Indir(base64: string, dosyaAdi: string): void {
  const ikili = atob(base64)
  const baytlar = new Uint8Array(ikili.length)
  for (let i = 0; i < ikili.length; i++) baytlar[i] = ikili.charCodeAt(i)
  const url = URL.createObjectURL(new Blob([baytlar], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }))
  const a = document.createElement('a')
  a.href = url
  a.download = dosyaAdi
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

/** "12 / 44 ders kontrol edildi" (toplam henüz bilinmiyorsa program aranıyor). */
export function ilerlemeMetni(d: Pick<KaynakOkumaDurumu, 'kontrol' | 'toplam'>): string {
  return d.toplam === 0 ? 'Bologna sitesinde program ve ders listesi aranıyor…' : `${d.kontrol} / ${d.toplam} ders kontrol edildi`
}

/** İlerleme çubuğunun yüzdesi (0–100). */
export const ilerlemeYuzdesi = (d: Pick<KaynakOkumaDurumu, 'kontrol' | 'toplam'>) =>
  d.toplam === 0 ? 0 : Math.min(100, Math.round((d.kontrol / d.toplam) * 100))

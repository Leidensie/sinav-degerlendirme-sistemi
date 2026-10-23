import { ogretimTuruAdi } from './etiketler'
import type { Donem, DersOzeti } from './types'

/** Güz önce, Bahar sonra; her dönemde ders kodu sırası (sunucu da bu sırayla gönderir). */
export function donemlereAyir(dersler: DersOzeti[]): { donem: Donem; dersler: DersOzeti[] }[] {
  const siralama = new Intl.Collator('tr')
  return (['Guz', 'Bahar'] as const).map((donem) => ({
    donem,
    dersler: dersler.filter((d) => d.donem === donem).sort((a, b) => siralama.compare(a.kod, b.kod)),
  }))
}

/** Seçicide gösterilecek yıllar: sunucunun listesi, adres çubuğundaki yıl listede yoksa o da eklenir. */
export function yilSecenekleri(sunucuYillari: string[], secili: string): string[] {
  if (sunucuYillari.includes(secili)) return sunucuYillari
  return [...sunucuYillari, secili].sort().reverse()
}

/** Ders kartı ve ders sayfasındaki alt bilgi: "NÖ+İÖ · 3. Sınıf" (belirtilmeyenler atlanır). */
export function dersEtiketleri(ders: Pick<DersOzeti, 'ogretimTuru' | 'sinif'>): string[] {
  return [ders.ogretimTuru ? ogretimTuruAdi[ders.ogretimTuru] : null, ders.sinif ? `${ders.sinif}. Sınıf` : null].filter(
    (e): e is string => e !== null,
  )
}

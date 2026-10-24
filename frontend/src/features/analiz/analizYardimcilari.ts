import type { SikDagilimi } from './types'

export type BasariSeviyesi = 'dusuk' | 'orta' | 'yuksek'

/** Soru bazlı başarı renkleri (GEREKSINIMLER §9.1): kırmızı &lt; %50 ≤ sarı &lt; %70 ≤ yeşil. */
export function basariSeviyesi(oran: number): BasariSeviyesi {
  if (oran < 50) return 'dusuk'
  if (oran < 70) return 'orta'
  return 'yuksek'
}

export const SIKLAR = ['A', 'B', 'C', 'D', 'E', '-'] as const

export type BirlesikSik = {
  ogrenciSayisi: number
  sayilar: Record<string, number>
  /** Seçili kitapçıkların hepsinde doğru şık aynıysa o şık(lar); farklıysa null. */
  dogruSiklar: string | null
}

/**
 * Şık dağılımını seçilen kitapçık(lar) için birleştirir ("Tümü" ya da tek kitapçık). Kitapçıklarda soruların şıkları farklı
 * sıralanmış olabilir; doğru şık kitapçıklar arasında farklıysa <c>dogruSiklar</c> boş döner ve arayüz bunu belirtir.
 */
export function siklariBirlestir(siklar: SikDagilimi[], kitapcik: string | null): BirlesikSik {
  const secilen = kitapcik === null ? siklar : siklar.filter((s) => s.kitapcik === kitapcik)
  const sayilar = Object.fromEntries(SIKLAR.map((h) => [h, secilen.reduce((t, s) => t + (s.sayilar[h] ?? 0), 0)]))
  const dogrular = new Set(secilen.map((s) => s.dogruSiklar))
  return {
    ogrenciSayisi: secilen.reduce((t, s) => t + s.ogrenciSayisi, 0),
    sayilar,
    dogruSiklar: dogrular.size === 1 ? [...dogrular][0] : null,
  }
}

/** "0–10" ... "90–100" (maks. puana oranla yüzde aralıkları). */
export const aralikEtiketi = (i: number) => `${i * 10}–${(i + 1) * 10}`

/** Ondalık sayıyı Türkçe biçimde gösterir (en fazla iki hane). */
export const sayiYaz = (deger: number | null | undefined, hane = 2) =>
  deger === null || deger === undefined ? '–' : deger.toLocaleString('tr-TR', { maximumFractionDigits: hane })

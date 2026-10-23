import { donemAdi, ogretimTuruUzunAdi } from './etiketler'
import { SINIFLAR } from './semalar'
import type { OgretimTuru } from './types'

/**
 * Yeni ders ve ders düzenleme pencerelerindeki açılır listeler. İlk seçenek boş değerdir; yeni derste etiketi de boştur
 * (alan tamamen boş görünür), düzenlemede "Belirtilmedi" yazar.
 */
export const ogretimTuruSecenekleri = (bosEtiket: string) => [
  { deger: '', etiket: bosEtiket },
  ...(Object.keys(ogretimTuruUzunAdi) as OgretimTuru[]).map((t) => ({ deger: t, etiket: ogretimTuruUzunAdi[t] })),
]

export const sinifSecenekleri = (bosEtiket: string) => [
  { deger: '', etiket: bosEtiket },
  ...SINIFLAR.map((s) => ({ deger: String(s), etiket: `${s}. Sınıf` })),
]

export const donemSecenekleri = [
  { deger: '', etiket: '' },
  ...(['Guz', 'Bahar'] as const).map((d) => ({ deger: d, etiket: donemAdi[d] })),
]

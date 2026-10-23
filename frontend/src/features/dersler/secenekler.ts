import { donemAdi, ogretimTuruUzunAdi } from './etiketler'
import { SINIFLAR } from './semalar'
import type { OgretimTuru } from './types'

/** Yeni ders ve ders düzenleme pencerelerindeki açılır listeler. */
export const ogretimTuruSecenekleri = [
  { deger: '', etiket: 'Belirtilmedi' },
  ...(Object.keys(ogretimTuruUzunAdi) as OgretimTuru[]).map((t) => ({ deger: t, etiket: ogretimTuruUzunAdi[t] })),
]

export const sinifSecenekleri = [
  { deger: '', etiket: 'Belirtilmedi' },
  ...SINIFLAR.map((s) => ({ deger: String(s), etiket: `${s}. Sınıf` })),
]

export const donemSecenekleri = (['Guz', 'Bahar'] as const).map((d) => ({ deger: d, etiket: donemAdi[d] }))

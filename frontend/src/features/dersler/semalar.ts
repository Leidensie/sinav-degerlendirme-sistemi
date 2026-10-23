import { z } from 'zod'
import type { DersOlusturIstegi } from './types'

/** Sunucudaki DersKodu / Ders kurallarıyla aynı (asıl kontrol sunucuda). */
export const DERS_KODU_EN_KISA = 2
export const DERS_KODU_EN_UZUN = 20
export const DERS_ADI_EN_UZUN = 200
export const SINIFLAR = [1, 2, 3, 4, 5, 6] as const

export const dersKoduSadele = (kod: string) => kod.trim().replace(/\s+/g, ' ').toLocaleUpperCase('tr')

export const yeniDersSemasi = z.object({
  kod: z
    .string()
    .transform(dersKoduSadele)
    .pipe(
      z
        .string()
        .min(1, 'Ders kodu giriniz.')
        .min(DERS_KODU_EN_KISA, `Ders kodu ${DERS_KODU_EN_KISA}–${DERS_KODU_EN_UZUN} karakter olmalıdır.`)
        .max(DERS_KODU_EN_UZUN, `Ders kodu ${DERS_KODU_EN_KISA}–${DERS_KODU_EN_UZUN} karakter olmalıdır.`)
        .regex(/^[\p{L}\p{N} -]+$/u, 'Ders kodu yalnızca harf, rakam, boşluk ve "-" içerebilir.'),
    ),
  ad: z
    .string()
    .trim()
    .min(1, 'Ders adı giriniz.')
    .max(DERS_ADI_EN_UZUN, `Ders adı en fazla ${DERS_ADI_EN_UZUN} karakter olabilir.`),
  donem: z.enum(['Guz', 'Bahar']),
  /** Boş = belirtilmedi. */
  ogretimTuru: z.enum(['', 'NormalOgretim', 'IkinciOgretim', 'NormalVeIkinciOgretim']),
  sinif: z.enum(['', '1', '2', '3', '4', '5', '6']),
})

export type YeniDersFormuGirdisi = z.input<typeof yeniDersSemasi>
export type YeniDersFormu = z.output<typeof yeniDersSemasi>

export function dersIstegi(form: YeniDersFormu, yil: string): DersOlusturIstegi {
  return {
    kod: form.kod,
    ad: form.ad,
    yil,
    donem: form.donem,
    ogretimTuru: form.ogretimTuru === '' ? null : form.ogretimTuru,
    sinif: form.sinif === '' ? null : Number(form.sinif),
  }
}

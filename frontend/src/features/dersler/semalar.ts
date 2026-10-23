import { z } from 'zod'
import type { Donem, DersGuncelleIstegi, DersOlusturIstegi, DersOzeti } from './types'

/** Sunucudaki DersKodu / Ders kurallarıyla aynı (asıl kontrol sunucuda). */
export const DERS_KODU_EN_KISA = 2
export const DERS_KODU_EN_UZUN = 20
export const DERS_ADI_EN_UZUN = 200
export const SINIFLAR = [1, 2, 3, 4, 5, 6] as const

const asciiKarsiliklari: Record<string, string> = { ı: 'I', i: 'I', İ: 'I', ş: 'S', Ş: 'S', ğ: 'G', Ğ: 'G', ü: 'U', Ü: 'U', ö: 'O', Ö: 'O', ç: 'C', Ç: 'C' }

/** Sunucudaki DersKodu.Normallestir ile aynı: Türkçe harfler ASCII'ye iner, büyük harf, boşluklar sadeleşir (bil301 = BİL301 = BIL301). */
export const dersKoduSadele = (kod: string) =>
  kod
    .trim()
    .replace(/\s+/g, ' ')
    .replace(/[ıiİşŞğĞüÜöÖçÇ]/g, (c) => asciiKarsiliklari[c])
    .toUpperCase()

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
  /** Boş başlar; seçilmesi zorunlu. */
  donem: z
    .enum(['', 'Guz', 'Bahar'])
    .refine((d) => d !== '', 'Dönem seçiniz.')
    .transform((d) => d as Donem),
  /** Boş = belirtilmedi. */
  ogretimTuru: z.enum(['', 'NormalOgretim', 'IkinciOgretim', 'NormalVeIkinciOgretim']),
  sinif: z.enum(['', '1', '2', '3', '4', '5', '6']),
})

/** Düzenlemede kod ve dönem değişmez. */
export const dersDuzenleSemasi = yeniDersSemasi.pick({ ad: true, ogretimTuru: true, sinif: true })

export type YeniDersFormuGirdisi = z.input<typeof yeniDersSemasi>
export type YeniDersFormu = z.output<typeof yeniDersSemasi>

/** Yeni Ders Ekle penceresi her açılışta bu boş değerlerle başlar (önceki giriş ve varsayılan seçim yok). */
export const BOS_YENI_DERS_FORMU: YeniDersFormuGirdisi = { kod: '', ad: '', donem: '', ogretimTuru: '', sinif: '' }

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

export type DersDuzenleFormu = z.infer<typeof dersDuzenleSemasi>

export function dersDuzenleFormu(ders: Pick<DersOzeti, 'ad' | 'ogretimTuru' | 'sinif'>): DersDuzenleFormu {
  const sinif = String(ders.sinif ?? '') as DersDuzenleFormu['sinif']
  return { ad: ders.ad, ogretimTuru: ders.ogretimTuru ?? '', sinif }
}

export function dersGuncelleIstegi(form: DersDuzenleFormu): DersGuncelleIstegi {
  const { ogretimTuru, sinif } = dersIstegi({ ...form, kod: '', donem: 'Guz' }, '')
  return { ad: form.ad, ogretimTuru, sinif }
}

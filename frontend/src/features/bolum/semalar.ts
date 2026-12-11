import { z } from 'zod'
import { dersIstegi, yeniDersSemasi } from '@/features/dersler/semalar'
import type { Donem, DersOlusturIstegi } from '@/features/dersler/types'

/** Açılır listedeki dönem değeri: "2026-2027|Guz". */
export const donemDegeri = (d: { yil: string; donem: Donem }) => `${d.yil}|${d.donem}`

export function donemCoz(deger: string): { yil: string; donem: Donem } | null {
  const [yil, donem] = deger.split('|')
  return yil && (donem === 'Guz' || donem === 'Bahar') ? { yil, donem } : null
}

/** Bölüm başkanının ders ekleme formu: ders alanları + açık dönemlerden biri + isteğe bağlı eğitmen. */
export const bolumDersSemasi = yeniDersSemasi.omit({ donem: true }).extend({
  donem: z.string().refine((d) => donemCoz(d) !== null, 'Dönem seçiniz.'),
  egitmenId: z.string(),
})

export type BolumDersFormuGirdisi = z.input<typeof bolumDersSemasi>
export type BolumDersFormu = z.output<typeof bolumDersSemasi>

export const BOS_BOLUM_DERS_FORMU: BolumDersFormuGirdisi = { kod: '', ad: '', donem: '', ogretimTuru: '', sinif: '', egitmenId: '' }

export function bolumDersIstegi(form: BolumDersFormu): DersOlusturIstegi {
  const donem = donemCoz(form.donem)
  if (!donem) throw new Error('Dönem seçilmedi.')
  return { ...dersIstegi({ ...form, donem: donem.donem }, donem.yil), egitmenId: form.egitmenId || null }
}

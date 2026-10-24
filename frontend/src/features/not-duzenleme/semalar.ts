import { z } from 'zod'
import type { KalemGirdisi } from './api'

/** Sunucudaki EkNotKurali ile aynı (asıl kontrol sunucuda). */
export const KALEM_ADI_EN_FAZLA = 40

export const kalemSemasi = z
  .object({
    ad: z.string().trim().min(1, 'Kalem adı giriniz.').max(KALEM_ADI_EN_FAZLA, `Kalem adı en fazla ${KALEM_ADI_EN_FAZLA} karakter olabilir.`),
    tur: z.enum(['EkPuan', 'AgirlikliNot']),
    agirlik: z.string(),
  })
  .transform((f, ctx): KalemGirdisi => {
    if (f.tur === 'EkPuan') return { ad: f.ad, tur: f.tur, agirlik: null }
    const agirlik = Number(f.agirlik.trim().replace(',', '.'))
    if (f.agirlik.trim() === '' || !Number.isFinite(agirlik) || agirlik <= 0 || agirlik > 100) {
      ctx.addIssue({ code: 'custom', path: ['agirlik'], message: "Ağırlık %0'dan büyük, en fazla %100 olmalıdır." })
      return z.NEVER
    }
    return { ad: f.ad, tur: f.tur, agirlik: Math.round(agirlik * 100) / 100 }
  })

export type KalemFormuGirdisi = z.input<typeof kalemSemasi>

export const BOS_KALEM_FORMU: KalemFormuGirdisi = { ad: '', tur: 'AgirlikliNot', agirlik: '' }

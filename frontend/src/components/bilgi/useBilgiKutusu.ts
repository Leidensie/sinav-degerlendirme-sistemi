import { useState } from 'react'
import { bilgiAcikMi, bilgiDurumuYaz } from '@/lib/bilgiDurumu'
import { BILGI_METINLERI, type BilgiAnahtari } from '@/lib/bilgiMetinleri'

export type BilgiKutusuDurumu = { anahtar: BilgiAnahtari; metin: string; acik: boolean; degistir: () => void }

/** Sayfanın bilgi kutusu: düğme ve kutu aynı durumu paylaşır. Anahtar değişince (sihirbaz adımı) o sayfanın kayıtlı durumu okunur. */
export function useBilgiKutusu(anahtar: BilgiAnahtari): BilgiKutusuDurumu {
  const [durumlar, setDurumlar] = useState<Partial<Record<BilgiAnahtari, boolean>>>({})
  const acik = durumlar[anahtar] ?? bilgiAcikMi(anahtar)
  const degistir = () => {
    bilgiDurumuYaz(anahtar, !acik)
    setDurumlar((d) => ({ ...d, [anahtar]: !acik }))
  }
  return { anahtar, metin: BILGI_METINLERI[anahtar], acik, degistir }
}

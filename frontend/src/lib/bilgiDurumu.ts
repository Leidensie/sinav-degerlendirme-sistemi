import type { BilgiAnahtari } from './bilgiMetinleri'

/** Bilgi kutusunun açık/kapalı durumu sayfa bazında tarayıcıda saklanır. Kayıt yoksa kutu açık gelir. */
type Depo = Pick<Storage, 'getItem' | 'setItem'>

export const bilgiDepoAnahtari = (anahtar: BilgiAnahtari) => `sds.bilgi.${anahtar}`

function tarayiciDeposu(): Depo | null {
  try {
    return typeof window === 'undefined' ? null : window.localStorage
  } catch {
    return null
  }
}

export function bilgiAcikMi(anahtar: BilgiAnahtari, depo: Depo | null = tarayiciDeposu()): boolean {
  try {
    return depo?.getItem(bilgiDepoAnahtari(anahtar)) !== '0'
  } catch {
    return true
  }
}

export function bilgiDurumuYaz(anahtar: BilgiAnahtari, acik: boolean, depo: Depo | null = tarayiciDeposu()): void {
  try {
    depo?.setItem(bilgiDepoAnahtari(anahtar), acik ? '1' : '0')
  } catch {
    // Depolama kapalıysa (gizli pencere vb.) durum yalnız bu oturumda kalır.
  }
}

import { createContext } from 'react'
import type { GirisYaniti, Kullanici } from './types'

export type Oturum = {
  kullanici: Kullanici | null
  /** Saklı token doğrulanıyor (sayfa yenilendiğinde). */
  yukleniyor: boolean
  oturumAc: (yanit: GirisYaniti) => void
  /** Kullanıcı "Çıkış Yap" dedi. Oturumun süresi dolduğunda ya da token geçersizleştiğinde false kalır. */
  elleCikildi: boolean
  cikisYap: () => void
}

export const OturumContext = createContext<Oturum | null>(null)

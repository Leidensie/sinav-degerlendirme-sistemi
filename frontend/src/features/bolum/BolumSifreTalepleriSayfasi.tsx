import { SifreTalepleriSayfasi } from '@/features/admin/SifreTalepleriSayfasi'
import { useBolumTabani } from './api'

/** Bölüm başkanına düşen şifre talepleri: bölümdeki öğretim elemanları ve yardımcılar. */
export function BolumSifreTalepleriSayfasi() {
  const taban = useBolumTabani()
  return (
    <SifreTalepleriSayfasi
      taban={taban}
      bilgiAnahtari="bolumSifreTalepleri"
      kimler="bölümünüzdeki öğretim elemanlarının ve yardımcıların"
    />
  )
}

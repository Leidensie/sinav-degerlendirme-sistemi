import type { SinavFormati, SinavTuru } from '@/features/dersler/types'

export type SinavDurumu = 'Taslak' | 'Tamamlandi'

export type Sinav = {
  id: string
  tur: SinavTuru
  format: SinavFormati
  durum: SinavDurumu
  /** 0–5: sihirbaz bir sonraki adımda açılır; 5 = sınav tamamlandı. */
  tamamlananAdim: number
  olusturmaTarihi: string
  guncellemeTarihi: string
  /** İsteğe bağlı sınav tarihi, "YYYY-MM-DD". */
  sinavTarihi: string | null
}

/** Dosyadaki 1 tabanlı satır; dosyanın geneliyle ilgiliyse boş. */
export type DosyaMesaji = { satir: number | null; mesaj: string }

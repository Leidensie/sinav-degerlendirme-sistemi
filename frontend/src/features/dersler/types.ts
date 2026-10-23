export type Donem = 'Guz' | 'Bahar'
export type OgretimTuru = 'NormalOgretim' | 'IkinciOgretim' | 'NormalVeIkinciOgretim'
export type SinavTuru = 'Vize' | 'Final' | 'Butunleme'
export type SinavFormati = 'CoktanSecmeli' | 'AcikUclu'

export type AkademikYillar = {
  guncelYil: string
  guncelDonem: Donem
  /** Yeniden eskiye. */
  yillar: string[]
}

export type DersOzeti = {
  id: string
  kod: string
  ad: string
  yil: string
  donem: Donem
  ogretimTuru: OgretimTuru | null
  sinif: number | null
}

export type Egitmen = { id: string; adSoyad: string; unvan: string | null }

/** Sınav yoksa format, durum ve adım boştur. */
export type SinavKarti = {
  tur: SinavTuru
  sinavVar: boolean
  format: SinavFormati | null
  durum: 'Taslak' | 'Tamamlandi' | null
  /** Taslakta sihirbazın tamamlanan son adımı. */
  tamamlananAdim: number | null
}

export type DersDetay = DersOzeti & {
  egitmenler: Egitmen[]
  sinavlar: SinavKarti[]
  donemDegerlendirmeAcik: boolean
  donemDegerlendirmeAciklamasi: string | null
  /** Derste hiç sınav kaydı yoksa true. */
  silinebilir: boolean
}

export type DersOlusturIstegi = {
  kod: string
  ad: string
  yil: string
  donem: Donem
  ogretimTuru: OgretimTuru | null
  sinif: number | null
}

/** Kod ve dönem değiştirilemez. */
export type DersGuncelleIstegi = Pick<DersOlusturIstegi, 'ad' | 'ogretimTuru' | 'sinif'>

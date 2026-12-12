export type Donem = 'Guz' | 'Bahar'
export type AkademikDonemDurumu = 'Acik' | 'Kapali' | 'Arsiv'
/** Kullanıcının dersteki yeri. */
/** Okuyucu: dersle bağı olmayan bölüm başkanı ya da Dekanlık, yalnız gönderilmiş raporu salt okunur görür. */
export type DersteRol = 'Egitmen' | 'Yardimci' | 'Okuyucu'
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
  donemDurumu: AkademikDonemDurumu
  /** Ders panosunda giriş yapan kullanıcının bu dersteki yeri. */
  rol: DersteRol | null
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
  rolum: DersteRol
  yardimcilar: Egitmen[]
  bolumAdi: string | null
}

export type YardimciAdayi = { id: string; adSoyad: string; unvan: string | null; eposta: string }

export type DersOlusturIstegi = {
  kod: string
  ad: string
  yil: string
  donem: Donem
  ogretimTuru: OgretimTuru | null
  sinif: number | null
  /** Verilirse dersin eğitmeni olarak atanır. */
  egitmenId?: string | null
}

/** Kod ve dönem değiştirilemez. */
export type DersGuncelleIstegi = Pick<DersOlusturIstegi, 'ad' | 'ogretimTuru' | 'sinif'>

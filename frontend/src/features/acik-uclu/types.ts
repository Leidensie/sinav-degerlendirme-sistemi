import type { DosyaMesaji, Sinav } from '@/features/sinav-sihirbazi/types'

/** Açık uçlu 2. adım: soru sayısı, maksimum puan ve soru tam puanları. */
export type SoruYapisi = {
  sinav: Sinav
  soruSayisi: number
  maksPuan: number
  dinamikPuan: boolean
  soruPuanlari: number[]
  kaydedildi: boolean
  tamamlandi: boolean
  /** Listedeki S1..Sn sütun sayısı; soru sayısı olarak önerilir. */
  onerilenSoruSayisi: number | null
}

export type PuanKaynagi = 'SinifListesi' | 'PuanDosyasi' | 'Elle'

export type NotYuklemeSatiri = {
  ogrenciNo: string
  adSoyad: string
  girdi: boolean
  toplam: number | null
  hamPuan: number | null
  sinavNotu: number | null
  /** Soru bazlı değilse null. */
  soruPuanlari: (number | null)[] | null
  kaynak: PuanKaynagi | null
  satirNo: number | null
  hatalar: string[]
  uyarilar: string[]
}

export type NotYukleme = {
  sinav: Sinav
  /** Soru sayısı adımı tamamlandı (puanlar doğrulanabilir). */
  hazir: boolean
  tamamlandi: boolean
  soruSayisi: number
  maksPuan: number
  soruPuanlari: number[]
  ogrenciler: NotYuklemeSatiri[]
  giren: number
  soruBazli: number
  tamamlanmaHatalari: string[]
}

export type SutunBilgisi = { no: number; baslik: string }

export type PuanYuklemeSonucu = {
  sutunSecimiGerekli: boolean
  sutunlar: SutunBilgisi[]
  yazilan: number
  girmedi: number
  soruSayisi: number
  listedeOlmayanlar: { satirNo: number; ogrenciNo: string; adSoyad: string }[]
  hatalar: DosyaMesaji[]
  uyarilar: DosyaMesaji[]
  tablo: NotYukleme | null
}

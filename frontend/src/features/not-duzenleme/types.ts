import type { Sinav } from '@/features/sinav-sihirbazi/types'
import type { DosyaMesaji } from '@/features/sinav-sihirbazi/types'

export type EkNotTuru = 'EkPuan' | 'AgirlikliNot'
export type PuanAlani = 'HamPuan' | 'DuzeltilmisPuan'
export type OgrenciDurumu = 'Girdi' | 'Girmedi' | 'GozArdi'

export type EkNotKalemi = {
  id: string
  ad: string
  tur: EkNotTuru
  /** Ağırlıklı notta yüzde (30 = %30); ek puanda boş. */
  agirlik: number | null
  sira: number
  degerEnAz: number
  degerEnFazla: number
  degerSayisi: number
}

/** Girmeyen öğrencide puan alanlarının değeri ("puan yok"). */
export const GIRMEDI_PUANI = -1

export type NotSatiri = {
  id: string
  ogrenciNo: string
  adSoyad: string
  /** Eşleştirmedeki durum; sınava girmiş sayılıp sayılmadığı `girdi`dir. */
  durum: OgrenciDurumu
  /** Sınava girmiş sayılır: optik kaydı eşleşti ya da "Girmedi" öğrenciye elle puan girildi. */
  girdi: boolean
  /** Optik kaydı yok ama elle puan girildi (optik kağıdı okunamadı / kayboldu). */
  elleGirdi: boolean
  kitapcik: string | null
  hesaplananHam: number
  hamPuan: number
  /** Kalem kimliği → değer (girilmemişse null). */
  kalemler: Record<string, number | null>
  hesaplananDuzeltilmis: number
  duzeltilmisPuan: number
  hamElle: boolean
  duzeltilmisElle: boolean
  hamDegisti: boolean
  duzeltilmisDegisti: boolean
  /** Düzeltilmiş puanın harf notu; sınava girmediyse null. */
  harf: string | null
}

export type HarfAraligi = { harf: string; altSinir: number }

/** Harf notu şeması (yönetmelikten; tamamlanmış sınavda sınava kopyalanan snapshot). */
export type HarfNotuSemasi = { ad: string; surum: number; araliklar: HarfAraligi[] }

export type HarfSayisi = { harf: string; sayi: number }

export type OzetIstatistik = {
  toplam: number
  giren: number
  ortalama: number | null
  medyan: number | null
  stdSapma: number | null
  enYuksek: number | null
  enDusuk: number | null
}

export type NotDuzenleme = {
  sinav: Sinav
  /** Eşleştirme adımı tamamlandı; tablo açık. */
  hazir: boolean
  tamamlandi: boolean
  maksPuan: number
  kalemler: EkNotKalemi[]
  agirlikToplami: number
  ogrenciler: NotSatiri[]
  ozet: OzetIstatistik
  tablodaOlmayanNumaralar: string[]
  gozArdiSayisi: number
  /** Harf sütununun şeması: tamamlanmış sınavda snapshot, taslakta güncel şema. */
  harfSemasi: HarfNotuSemasi
}

export type ElleDuzeltme = {
  sira: number
  alan: PuanAlani
  eskiPuan: number | null
  yeniPuan: number | null
  hesaplananPuan: number | null
  aciklama: string | null
  /** Puan, öğrenci "Girmedi" görünürken girildi. */
  girmeyeneGirildi: boolean
  kullanici: string
  tarih: string
}

export type SutunBilgisi = { no: number; baslik: string }

export type EkNotYuklemeSonucu = {
  sutunSecimiGerekli: boolean
  sutunlar: SutunBilgisi[]
  kalemId: string | null
  kalemAdi: string | null
  yazilan: number
  girmeyen: number
  listedeOlmayanlar: { satirNo: number; ogrenciNo: string; adSoyad: string }[]
  bosDeger: number
  hatalar: DosyaMesaji[]
  uyarilar: DosyaMesaji[]
  tablo: NotDuzenleme | null
}

/** Excel yüklemesinde değerlerin yazılacağı kalem: mevcut ya da yeni. */
export type YuklemeHedefi =
  | { tur: 'mevcut'; kalemId: string }
  | { tur: 'yeni'; ad: string; kalemTuru: EkNotTuru; agirlik: number | null }

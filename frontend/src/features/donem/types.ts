import type { Donem, SinavFormati, SinavTuru } from '@/features/dersler/types'
import type { DosyaMesaji } from '@/features/sinav-sihirbazi/types'
import type { HarfNotuSemasi, HarfSayisi, OzetIstatistik, SutunBilgisi } from '@/features/not-duzenleme/types'

export type DonemDurumu = 'Gecti' | 'Sartli' | 'Kaldi'
export type EtkinSinav = 'Yok' | 'Final' | 'Butunleme'

export type NotlandirmaYonetmeligi = {
  harfSemasi: HarfNotuSemasi
  vizeAgirligi: number
  finalAgirligi: number
  gecmeEsigi: number
  sartliHarfler: string[]
  ganoEsigi: number
}

/** Dönem kaydına kopyalanmış kurallar (snapshot). */
export type DonemKurallari = { yonetmelik: NotlandirmaYonetmeligi; ciktiEsigi: number }

export type DonemOzeti = {
  toplam: number
  /** En az bir sınava giren. */
  giren: number
  gecti: number
  sartli: number
  /** Sınavlara girip kalanlar. */
  kaldi: number
  sinavlaraGirmedi: number
  /** Geçti / Giren (%); şartlılar başarılı sayılmaz. */
  basariOrani: number | null
  agirlikli: OzetIstatistik
}

export type DonemSinavOzeti = {
  tur: SinavTuru
  format: SinavFormati
  maksPuan: number
  ozet: OzetIstatistik
  basariOrani: number | null
  sinavTarihi: string | null
}

export type DonemOgrencisi = {
  ogrenciNo: string
  adSoyad: string
  /** 100 üzerinden; girmediyse ya da listede yoksa null ("-"). */
  vize: number | null
  final: number | null
  butunleme: number | null
  etkin: number | null
  etkinSinav: EtkinSinav
  agirlikli: number
  harf: string
  durum: DonemDurumu
  /** Hiçbir sınava girmedi (düşük notla kalandan ayrı). */
  sinavlaraGirmedi: boolean
  ganoIleKarar: boolean
  gano: number | null
  /** Bulunmadığı ana sınav listeleri. */
  eksikListeler: SinavTuru[]
}

export type DonemCiktisi = {
  ogrenmeCiktisiId: string
  kod: string
  aciklama: string
  sinavlar: { tur: SinavTuru; ortalama: number | null; ulasanOrani: number | null; ogrenciSayisi: number }[]
  ortalama: number | null
  ulasanOrani: number | null
  ogrenciSayisi: number
  ulasanSayisi: number
}

export type DonemDegerlendirmesi = {
  ders: { id: string; kod: string; ad: string; akademikYil: string; donem: Donem }
  kurallar: DonemKurallari
  kuralTarihi: string
  guncelKurallarFarkli: boolean
  ozet: DonemOzeti
  harfDagilimi: HarfSayisi[]
  /** Girenlerin ağırlıklı ortalaması: 0–10 ... 90–100. */
  agirlikliDagilim: number[]
  sinavlar: DonemSinavOzeti[]
  ogrenciler: DonemOgrencisi[]
  ciktilar: DonemCiktisi[]
  uyarilar: string[]
}

export type GanoYuklemeSonucu = {
  sutunSecimiGerekli: boolean
  sutunlar: SutunBilgisi[]
  yazilan: number
  listedeOlmayanlar: { satirNo: number; ogrenciNo: string; adSoyad: string }[]
  bosDeger: number
  hatalar: DosyaMesaji[]
  uyarilar: DosyaMesaji[]
  rapor: DonemDegerlendirmesi | null
}

import type { Donem, SinavTuru } from '@/features/dersler/types'
import type { Sinav } from '@/features/sinav-sihirbazi/types'

export type Kitapcik = {
  kitapcik: string
  /** Anahtardaki doğru şıklar (soru sırasıyla). */
  cevaplar: string[]
  puanlar: number[]
  /** Kaydedilmiş A eşlemesi: aSorulari[j - 1] = j. sorunun A karşılığı. A kitapçığında ya da kaydedilmediyse null. */
  aSorulari: number[] | null
  /** Soru sırasıyla şık eşlemesi ("CABD": bu kitapçığın A şıkkı A kitapçığında C'dir); girilmediyse null. */
  sikEslemeleri?: (string | null)[] | null
}

export type SinavCiktisi = {
  id: string
  ogrenmeCiktisiId: string
  sira: number
  kod: string
  aciklama: string
  /** A kitapçığına göre. */
  sorular: number[]
  toplamPuan: number
}

export type OgrenmeCiktilari = {
  sinav: Sinav
  dersKodu: string
  hazir: boolean
  tamamlandi: boolean
  soruSayisi: number
  /** A kitapçığına göre soru puanları. */
  soruPuanlari: number[]
  kitapcikEslemesiGerekli: boolean
  kitapcikEslemesiTamam: boolean
  kitapciklar: Kitapcik[]
  eslemeUyarilari: string[]
  ciktilar: SinavCiktisi[]
  uyarilar: string[]
  tamamlanmaHatalari: string[]
}

/** "Öğrenme Çıktılarını Getir" listesindeki çıktı. */
export type KaynakCiktisi = { id: string; aciklama: string; kullanimlar: string[] }

export type KopyaCiktisi = { ogrenmeCiktisiId: string; aciklama: string; sorular: number[] }

export type KopyaKaynagi = {
  sinavId: string
  yil: string
  donem: Donem
  tur: SinavTuru
  soruSayisi: number | null
  uygun: boolean
  ciktilar: KopyaCiktisi[]
}

/** Arayüzdeki düzenlenebilir çıktı; kaydedilene kadar yereldir. */
export type TaslakCikti = {
  /** Listede kararlı anahtar (React key). */
  anahtar: string
  /** Katalogdaki kalıcı kimlik; yeni çıktıda null. */
  ogrenmeCiktisiId: string | null
  aciklama: string
  sorular: number[]
}

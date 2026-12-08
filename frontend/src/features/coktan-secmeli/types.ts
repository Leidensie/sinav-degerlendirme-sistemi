import type { DosyaMesaji, Sinav } from '@/features/sinav-sihirbazi/types'

export type AlanAraligi = { baslangic: number; bitis: number }

export type OptikFormatAyari = {
  ogrenciNo: AlanAraligi
  adSoyad: AlanAraligi
  kitapcik: AlanAraligi
  sinavTuru: AlanAraligi | null
  cevapBaslangic: number
  cevapBitis: number | null
}

export type OptikDosyasi = {
  dosyaAdi: string
  boyut: number
  yuklemeTarihi: string
  kodlama: string | null
  kayitSayisi: number
  soruSayisi: number
  bosNumaraSayisi: number
  /** Numarası 000000000 olan cevap anahtarı satırları; öğrenci sayılmaz. */
  anahtarSatiriSayisi: number
  hatalar: DosyaMesaji[]
  uyarilar: DosyaMesaji[]
}

export type SinifListesiDosyasi = {
  sira: number
  dosyaAdi: string
  boyut: number
  yuklemeTarihi: string
  ogrenciSayisi: number
  hatalar: DosyaMesaji[]
  uyarilar: DosyaMesaji[]
}

export type Dosyalar = {
  sinav: Sinav
  optik: OptikDosyasi | null
  sinifListeleri: SinifListesiDosyasi[]
  sinifListesiEnFazla: number
  birlesimHatalari: DosyaMesaji[]
  birlesimUyarilari: DosyaMesaji[]
  ogrenciSayisi: number
  tamam: boolean
  guncelOptikFormat: OptikFormatAyari
}

/** cevaplar: soru başına doğru şıklar ("A", "CD"); girilmemişse "". */
export type KitapcikAnahtari = {
  kitapcik: string
  kaynakSatirNo: number | null
  cevaplar: string[]
  puanlar: number[]
}

export type AnahtarFormu = {
  maksPuan: number
  soruSayisi: number
  kitapcikSayisi: number
  dinamikPuan: boolean
  cokluDogru: boolean
  kitapciklar: KitapcikAnahtari[]
}

export type CevapAnahtari = AnahtarFormu & {
  sinav: Sinav
  kaydedildi: boolean
  tamamlandi: boolean
  onerilenSoruSayisi: number | null
  onerilenKitapcikSayisi: number
  uyarilar: string[]
  tamamlanmaHatalari: string[]
}

/** anahtarSatiri: numarası 000000000 olan cevap anahtarı satırı (öğrenci sayılmaz). */
export type OptikSatiri = {
  satirNo: number
  ogrenciNo: string
  adSoyad: string
  kitapcik: string | null
  cevaplar: string
  anahtarSatiri: boolean
}

export type EslesmeKaynagi = 'Otomatik' | 'Oneri' | 'Elle'

export type EslestirmeOptik = {
  id: string
  satirNo: number
  ogrenciNo: string
  numaraBos: boolean
  adSoyad: string
  kitapcik: string | null
  seciliKitapcik: string | null
  etkinKitapcik: string | null
  kitapcikSecilmeli: boolean
  eslesenListeId: string | null
  eslesmeKaynagi: EslesmeKaynagi | null
  gozArdi: boolean
  adUyumsuz: boolean
}

export type EslestirmeListe = {
  id: string
  dosyaSira: number
  satirNo: number
  ogrenciNo: string
  adSoyad: string
  eslesenOptikId: string | null
  gozArdi: boolean
  hataliOptikSatirNo: number | null
}

export type OneriTuru = 'BenzerNumara' | 'BenzerAd' | 'OkunamayanHane'

/** farkliHane: benzer numara önerisinde farklı, okunamayan hane önerisinde ilk okunamayan hane (0 tabanlı); ad önerisinde boş. */
export type EslesmeOnerisi = { optikId: string; listeId: string; tur: OneriTuru; farkliHane: number | null }

export type HataliOptikSatiri = { satirNo: number; ogrenciNo: string | null; adSoyad: string | null; mesaj: string }

export type Eslestirme = {
  sinav: Sinav
  optik: EslestirmeOptik[]
  liste: EslestirmeListe[]
  oneriler: EslesmeOnerisi[]
  hataliSatirlar: HataliOptikSatiri[]
  kitapciklar: string[]
  sayilar: {
    optikToplam: number
    optikEslesmemis: number
    optikGozArdi: number
    listeToplam: number
    listeEslesmemis: number
    listeGozArdi: number
    eslesen: number
    oneri: number
  }
  tamamlanmaHatalari: string[]
  tamamlandi: boolean
}

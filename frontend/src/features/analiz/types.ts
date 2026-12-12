import type { Donem, SinavFormati, SinavTuru } from '@/features/dersler/types'
import type { HarfNotuSemasi, HarfSayisi, OzetIstatistik } from '@/features/not-duzenleme/types'
import type { Sinav } from '@/features/sinav-sihirbazi/types'

export type GenelBilgi = {
  dersKodu: string
  dersAdi: string
  akademikYil: string
  donem: Donem
  sinavTuru: SinavTuru
  format: SinavFormati
  soruSayisi: number
  maksPuan: number
  kitapcikSayisi: number
  tamamlanmaTarihi: string | null
  /** İsteğe bağlı sınav tarihi, "YYYY-MM-DD". */
  sinavTarihi: string | null
  /** Öğretim elemanının kaydettiği genel değerlendirme (TF-BM-SBA-01 "Sınavın Değerlendirmesi"); yoksa null. */
  degerlendirme?: string | null
}

/** sayilar: "A".."E" ve "-" (boş) → öğrenci sayısı. */
export type SikDagilimi = { kitapcik: string; kitapcikSoruNo: number; dogruSiklar: string; ogrenciSayisi: number; sayilar: Record<string, number> }

export type SoruAnalizi = {
  /** A kitapçığına göre. */
  soruNo: number
  puan: number
  ogrenciSayisi: number
  dogruSayisi: number
  dogruOrani: number | null
  ciktilar: string[]
  siklar: SikDagilimi[]
}

export type CiktiAnalizi = {
  id: string
  ogrenmeCiktisiId: string
  kod: string
  aciklama: string
  sorular: number[]
  toplamPuan: number
  /** Hesaplanamıyorsa (soru bağlı değil) null; %0 gösterilmez. */
  ortalama: number | null
  ulasanOrani: number | null
  ogrenciSayisi: number
  ulasanSayisi: number
}

export type Cevap = { soruNo: number; kitapcikSoruNo: number; verilen: string; dogruSiklar: string; dogru: boolean; puan: number; alinan: number }

export type OgrenciAnalizi = {
  ogrenciNo: string
  adSoyad: string
  kitapcik: string | null
  elleGirdi: boolean
  hamPuan: number
  duzeltilmisPuan: number
  /** Optik cevabı olmayan (elle puan girilen) öğrencide null. */
  cevaplar: Cevap[] | null
  /** Sınav çıktısı kimliği → öğrenci çıktı başarısı (%). */
  ciktiBasarilari: Record<string, number | null>
  harf: string
}

export type SinavAnalizi = {
  sinav: Sinav
  genel: GenelBilgi
  kurallar: { gecmeEsigi: number; ciktiEsigi: number }
  ozet: OzetIstatistik
  basariOrani: number | null
  basariliSayisi: number
  /** 0–10, ..., 90–100 aralıklarındaki öğrenci sayıları. */
  puanDagilimi: number[]
  soruAnaliziOgrenciSayisi: number
  optiksizGirenSayisi: number
  sorular: SoruAnalizi[]
  ciktilar: CiktiAnalizi[]
  ogrenciler: OgrenciAnalizi[]
  /** Sınav tamamlanırken kopyalanan harf notu şeması. */
  harfSemasi: HarfNotuSemasi
  /** Sınava girenlerin harf dağılımı (şema sırasıyla). */
  harfDagilimi: HarfSayisi[]
}

/** Açık uçlu soru analizi: sorudan alınan ortalama puan ve tam puana oranı. */
export type AcikSoruAnalizi = {
  soruNo: number
  tamPuan: number
  ogrenciSayisi: number
  /** Soru bazlı puanı olan öğrenci yoksa null. */
  ortalama: number | null
  basariYuzdesi: number | null
  ciktilar: string[]
}

export type AcikOgrenciAnalizi = {
  ogrenciNo: string
  adSoyad: string
  elleGirdi: boolean
  hamPuan: number
  duzeltilmisPuan: number
  /** Yalnız toplam puan verildiyse null. */
  soruPuanlari: number[] | null
  ciktiBasarilari: Record<string, number | null>
  harf: string
}

/** Açık Uçlu Sınav Analizi (GEREKSINIMLER §9.2); şık dağılımı ve kitapçık yok. */
export type AcikUcluAnalizi = {
  sinav: Sinav
  genel: GenelBilgi
  kurallar: { gecmeEsigi: number; ciktiEsigi: number }
  ozet: OzetIstatistik
  basariOrani: number | null
  basariliSayisi: number
  puanDagilimi: number[]
  soruBazliOgrenciSayisi: number
  soruPuansizGirenSayisi: number
  /** Kimsenin soru bazlı puanı yok: çıktı başarısı "hesaplanamadı" (%0 değil). */
  soruBazliPuanYok: boolean
  sorular: AcikSoruAnalizi[]
  ciktilar: CiktiAnalizi[]
  ogrenciler: AcikOgrenciAnalizi[]
  harfSemasi: HarfNotuSemasi
  harfDagilimi: HarfSayisi[]
}

export type CevapDurumu = 'Dogru' | 'Yanlis' | 'Bos'

/** Kağıttaki cevap: öğrencinin işaretlediği şık ve kendi kitapçığındaki doğru şık(lar). */
export type KagitCevabi = { verilen: string; dogru: string; durum: CevapDurumu }

export type IokKagidi = { ogrenciNo: string; adSoyad: string; puan: number; soruPuanlari: number[]; cevaplar: KagitCevabi[] | null }

export type IokSorusu = { soruNo: number; puan: number; sinifOrtalamasi: number | null }

export type IokKagitlari = {
  kagitSayisi: number
  enFazlaKagit: number
  ortalama: number | null
  cevapli: boolean
  sorular: IokSorusu[]
  iyi: IokKagidi[]
  orta: IokKagidi[]
  kotu: IokKagidi[]
}

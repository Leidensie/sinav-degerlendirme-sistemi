/** Açık uçlu sınav arayüz yardımcıları (asıl kurallar sunucuda: AcikUcluPuanKurali). */

export const SORU_EN_FAZLA = 200
export const MAKS_PUAN_EN_FAZLA = 1000

/** "7,5" ve "7.5" kabul edilir; boş metin null (girmedi), sayı değilse undefined. */
export function puanOku(metin: string): number | null | undefined {
  const temiz = metin.trim().replace(',', '.')
  if (temiz === '') return null
  const sayi = Number(temiz)
  return Number.isFinite(sayi) ? sayi : undefined
}

/** "Puanları eşit dağıt": maksimum puan sorulara eşit bölünür (sunucu da aynısını hesaplar). */
export const esitTamPuanlar = (maks: number, soru: number) => Array.from({ length: soru }, () => maks / soru)

/** Uzunluğu soru sayısına getirir: fazlası atılır, eksik sorular verilen değerle tamamlanır. */
export const boyutla = <T,>(liste: readonly T[], uzunluk: number, dolgu: T): T[] =>
  Array.from({ length: uzunluk }, (_, i) => (i < liste.length ? liste[i] : dolgu))

/** Soru yapısının istemcide hızlı denetimi (düğme durumu için); null = geçerli. */
export function yapiHatasi(soru: number, maks: number, dinamik: boolean, puanlar: readonly number[]): string | null {
  if (!Number.isInteger(soru) || soru < 1 || soru > SORU_EN_FAZLA) return `Soru sayısı 1 ile ${SORU_EN_FAZLA} arasında olmalıdır.`
  if (!Number.isFinite(maks) || maks <= 0 || maks > MAKS_PUAN_EN_FAZLA) return `Maksimum puan 0'dan büyük ve en fazla ${MAKS_PUAN_EN_FAZLA} olmalıdır.`
  if (dinamik) return null
  if (puanlar.some((p) => !Number.isFinite(p) || p <= 0)) return "Her sorunun tam puanı 0'dan büyük olmalıdır."
  const toplam = puanlar.reduce((t, p) => t + p, 0)
  if (Math.abs(toplam - maks) > 1e-9) return `Soru tam puanlarının toplamı ${sayi(toplam)}; maksimum puana (${sayi(maks)}) eşit olmalıdır.`
  return null
}

/** Soru bazlı girişte toplam (boş soru 0); hiç soru puanı yoksa null. */
export function soruToplami(puanlar: readonly (number | null)[]): number | null {
  return puanlar.some((p) => p !== null) ? puanlar.reduce<number>((t, p) => t + (p ?? 0), 0) : null
}

export const sayi = (d: number | null | undefined) => (d === null || d === undefined ? '–' : d.toLocaleString('tr-TR', { maximumFractionDigits: 2 }))

/** "10 soru, maksimum 100 puan olarak tanımlandı" (GEREKSINIMLER §8). */
export const yapiOzeti = (soru: number, maks: number) => `${soru} soru, maksimum ${sayi(maks)} puan olarak tanımlandı`

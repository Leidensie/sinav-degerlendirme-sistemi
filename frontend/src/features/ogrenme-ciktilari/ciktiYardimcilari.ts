import type { KaynakCiktisi, SinavCiktisi, TaslakCikti } from './types'

const TURKCE: Record<string, string> = { ı: 'I', i: 'I', İ: 'I', ş: 'S', Ş: 'S', ğ: 'G', Ğ: 'G', ü: 'U', Ü: 'U', ö: 'O', Ö: 'O', ç: 'C', Ç: 'C' }

/**
 * "Aynı metin" karşılaştırması (sunucudaki CiktiMetni.KarsilastirmaAnahtari ile aynı): Türkçe harf, büyük/küçük harf, boşluk ve
 * noktalama farkı yok sayılır.
 */
export function karsilastirmaAnahtari(metin: string): string {
  return [...metin]
    .map((c) => TURKCE[c] ?? c.toUpperCase())
    .filter((c) => /[\p{L}\p{N}]/u.test(c))
    .join('')
}

/** Baştaki/sondaki boşlukları atar, iç boşlukları teke indirir. */
export const metniTemizle = (metin: string) => metin.replace(/\s+/g, ' ').trim()

export type EklemeSonucu =
  | { tur: 'bos' }
  | { tur: 'listede'; kod: string }
  | { tur: 'katalogda'; cikti: KaynakCiktisi }
  | { tur: 'yeni' }

/**
 * Yeni çıktı eklenirken: metin listede zaten varsa engellenir; dersin önceki bir çıktısıyla aynıysa o çıktı önerilir
 * (hoca isterse yine de yeni çıktı olarak ekler).
 */
export function eklemeDenetle(metin: string, liste: TaslakCikti[], katalog: KaynakCiktisi[]): EklemeSonucu {
  const anahtar = karsilastirmaAnahtari(metin)
  if (anahtar === '') return { tur: 'bos' }
  const listedeki = liste.findIndex((c) => karsilastirmaAnahtari(c.aciklama) === anahtar)
  if (listedeki >= 0) return { tur: 'listede', kod: `ÖÇ${listedeki + 1}` }
  const kullanilan = new Set(liste.map((c) => c.ogrenmeCiktisiId))
  const katalogdaki = katalog.find((k) => !kullanilan.has(k.id) && karsilastirmaAnahtari(k.aciklama) === anahtar)
  return katalogdaki ? { tur: 'katalogda', cikti: katalogdaki } : { tur: 'yeni' }
}

let sayac = 0
export const yeniAnahtar = () => `c${++sayac}`

export const taslaga = (c: SinavCiktisi): TaslakCikti => ({
  anahtar: yeniAnahtar(),
  ogrenmeCiktisiId: c.ogrenmeCiktisiId,
  aciklama: c.aciklama,
  sorular: [...c.sorular],
})

/** Taslak sunucudaki halden farklı mı (kaydedilmemiş değişiklik). */
export function degistiMi(taslak: TaslakCikti[], sunucu: SinavCiktisi[]): boolean {
  if (taslak.length !== sunucu.length) return true
  return taslak.some((t, i) => {
    const s = sunucu[i]
    return t.ogrenmeCiktisiId !== s.ogrenmeCiktisiId || t.aciklama !== s.aciklama || t.sorular.join(',') !== s.sorular.join(',')
  })
}

/** Kaydetmeyi engellemeyen uyarılar (sunucudaki kuralın aynısı, kaydetmeden önce gösterilir). */
export function ciktiUyarilari(taslak: TaslakCikti[], soruSayisi: number): { bagsizSorular: number[]; sorusuzKodlar: string[] } {
  if (taslak.length === 0) return { bagsizSorular: [], sorusuzKodlar: [] }
  const bagli = new Set(taslak.flatMap((c) => c.sorular))
  return {
    bagsizSorular: Array.from({ length: soruSayisi }, (_, i) => i + 1).filter((s) => !bagli.has(s)),
    sorusuzKodlar: taslak.flatMap((c, i) => (c.sorular.length === 0 ? [`ÖÇ${i + 1}`] : [])),
  }
}

/** Sayının okunuşuna göre yönelme eki ("ÖÇ2'ye", "ÖÇ4'e", "ÖÇ6'ya"). */
export function yonelmeEki(sayi: number): string {
  const n = Math.abs(sayi)
  const birler = n % 10
  const onlar = Math.floor(n / 10) % 10
  if ([1, 3, 4, 5, 8].includes(birler)) return "'e"
  if (birler === 2 || birler === 7) return "'ye"
  if (birler === 6) return "'ya"
  if (birler === 9 || n === 0) return "'a"
  if (onlar === 0) return "'e"
  if (onlar === 2 || onlar === 5) return "'ye"
  if (onlar === 7 || onlar === 8) return "'e"
  return "'a"
}

/** Satırda sürükleyerek aralık seçimi: başlangıç ile bitiş arasındaki sorular eklenir ya da çıkarılır. */
export function araligiUygula(sorular: number[], bas: number, bit: number, ekle: boolean): number[] {
  const [a, b] = bas <= bit ? [bas, bit] : [bit, bas]
  const kume = new Set(sorular)
  for (let s = a; s <= b; s++) {
    if (ekle) kume.add(s)
    else kume.delete(s)
  }
  return [...kume].sort((x, y) => x - y)
}

/**
 * Kitapçık eşlemesinin metin olarak girilmesi: "6, 25, 22 ..." ya da "6 25 22". Sayı olmayan parça hata verir;
 * eksik ya da fazla sayı uyarıyla kabul edilmez.
 */
export function eslemeMetniAyristir(metin: string, soruSayisi: number): { degerler: (number | null)[] } | { hata: string } {
  const parcalar = metin.split(/[\s,;]+/).filter((p) => p !== '')
  if (parcalar.some((p) => !/^\d+$/.test(p))) return { hata: 'Yalnızca virgül ya da boşlukla ayrılmış soru numaraları girin.' }
  const sayilar = parcalar.map(Number)
  if (sayilar.length !== soruSayisi) return { hata: `${soruSayisi} numara bekleniyordu, ${sayilar.length} girildi.` }
  if (sayilar.some((s) => s < 1 || s > soruSayisi)) return { hata: `Numaralar 1 ile ${soruSayisi} arasında olmalıdır.` }
  return { degerler: sayilar }
}

/** Eşlemede birden fazla kez seçilen A numaraları. */
export function tekrarEdenler(degerler: (number | null)[]): Set<number> {
  const gorulen = new Set<number>()
  const tekrar = new Set<number>()
  for (const d of degerler) {
    if (d === null) continue
    if (gorulen.has(d)) tekrar.add(d)
    gorulen.add(d)
  }
  return tekrar
}

/** Yüzde gösterimi: tek ondalık, Türkçe ("%64,3"); boşsa tire. */
export function yuzde(deger: number | null | undefined): string {
  if (deger === null || deger === undefined) return '–'
  return `%${deger.toLocaleString('tr-TR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })}`
}
